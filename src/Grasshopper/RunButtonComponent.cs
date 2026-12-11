// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Grasshopper.Kernel;
using Rhino;

namespace PachyTusk.Grasshopper
{
    public abstract class RunButtonComponent : GH_Component
    {
        private Task<object> _task;
        private CancellationTokenSource _cancellationSource;
        private object _lastResult;
        private string _lastError;
        private bool _isLastCanceled;
        private bool? _lastRun;
        private bool _hasPendingStart;
        private string _progress = string.Empty;

        protected RunButtonComponent(string name, string nickname, string description, string subCategory)
            : base(name, nickname, description, Tab.Name, subCategory)
        {
        }

        protected abstract int RunInput { get; }

        public override void RemovedFromDocument(GH_Document document)
        {
            _cancellationSource?.Cancel();
            base.RemovedFromDocument(document);
        }

        // -- [GH-41] Cancel task on document close --------------------------------------------- --
        // Signals cancellation when the Grasshopper document closes or unloads.
        public override void DocumentContextChanged(GH_Document document, GH_DocumentContext context)
        {
            if (context == GH_DocumentContext.Close || context == GH_DocumentContext.Unloaded)
            {
                _cancellationSource?.Cancel();
            }

            base.DocumentContextChanged(document, context);
        }

        // -- [GH-42] Register boolean Run toggle input ----------------------------------------- --
        // Adds the standard boolean Run toggle input parameter at the end of a component.
        protected static void AddRun(GH_InputParamManager p, string what)
        {
            p.AddBooleanParameter(
                "Run",
                "Run",
                $"Connect a Boolean Toggle: true starts the {what}; false cancels it.",
                GH_ParamAccess.item,
                false);
        }

        protected static string Folder(IGH_DataAccess dataAccess, int input)
        {
            string folder = null;
            return dataAccess.GetData(input, ref folder) && !string.IsNullOrWhiteSpace(folder) ? folder : null;
        }

        protected abstract IEnumerable<string> Missing(IGH_DataAccess dataAccess);

        protected abstract object Collect(IGH_DataAccess dataAccess);

        protected abstract object Work(object input, IProgress<string> report, CancellationToken cancel);

        protected abstract void Output(IGH_DataAccess dataAccess, object result);

        protected virtual void Preview(IGH_DataAccess dataAccess)
        {
        }

        // -- [GH-43] Drive background run-button lifecycle ------------------------------------- --
        // Manages rising/falling Run toggle edges, background task launch, cancellation, and UI.
        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            List<string> multipleInputs = Params.Input
                .Where(param => param.Access == GH_ParamAccess.item && param.VolatileDataCount > 1)
                .Select(param => param.Name)
                .ToList();
            if (multipleInputs.Count > 0 || dataAccess.Iteration > 0)
            {
                if (dataAccess.Iteration == 0)
                {
                    foreach (string name in multipleInputs)
                    {
                        AddRuntimeMessage(GH_RuntimeMessageLevel.Error, Messages.Multiple(name));
                    }
                }

                return;
            }

            Preview(dataAccess);
            List<string> missing = Missing(dataAccess).ToList();
            bool run = false;
            dataAccess.GetData(RunInput, ref run);
            bool isRising = run && _lastRun == false;
            bool isFalling = !run && _lastRun == true;
            _lastRun = run;

            if (_task != null && _task.IsCompleted)
            {
                _isLastCanceled = _task.IsCanceled;
                if (_task.IsFaulted)
                {
                    _lastError = _task.Exception?.GetBaseException().Message;
                    _lastResult = null;
                }
                else if (_task.IsCanceled)
                {
                    _lastError = null;
                    _lastResult = null;
                }
                else
                {
                    _lastError = null;
                    _lastResult = _task.Result;
                }

                _task = null;
                _cancellationSource?.Dispose();
                _cancellationSource = null;
            }

            if (isFalling)
            {
                _hasPendingStart = false;
                if (_task != null)
                {
                    _cancellationSource?.Cancel();
                }
            }

            if (isRising && _task != null)
            {
                _hasPendingStart = true;
            }

            if (run && _task == null && (isRising || _hasPendingStart))
            {
                _hasPendingStart = false;
                foreach (string message in missing)
                {
                    AddRuntimeMessage(GH_RuntimeMessageLevel.Error, message);
                }

                object input = missing.Count == 0 ? Collect(dataAccess) : null;
                if (input == null)
                {
                    _lastResult = null;
                    _lastError = null;
                    _isLastCanceled = false;
                    Message = "Error";
                    Output(dataAccess, null);
                    return;
                }

                _lastError = null;
                _isLastCanceled = false;
                _progress = string.Empty;
                _cancellationSource = new CancellationTokenSource();
                CancellationToken token = _cancellationSource.Token;
                _task = Task.Run(() => Work(input, new SyncProgress(status => _progress = status), token), token);
                _task.ContinueWith(_ => RhinoApp.InvokeOnUiThread((Action)(() =>
                {
                    if (OnPingDocument() != null)
                    {
                        ExpireSolution(true);
                    }
                })));
            }

            if (_task != null)
            {
                Message = _cancellationSource != null && _cancellationSource.IsCancellationRequested
                    ? "Canceling..."
                    : "Running...";
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, $"Running: {_progress}");
            }
            else
            {
                Message = _lastError != null
                    ? "Error"
                    : _isLastCanceled
                        ? "Canceled"
                        : _lastResult != null
                            ? "Done"
                            : null;
            }

            if (_lastError != null)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, _lastError);
            }

            foreach (string message in missing)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, message);
            }

            Output(dataAccess, _lastResult);
        }

        protected bool IsInputEmpty(int input)
        {
            return !Params.Input[input].VolatileData.AllData(true).Any();
        }

        private sealed class SyncProgress : IProgress<string>
        {
            private readonly Action<string> _report;

            public SyncProgress(Action<string> report)
            {
                _report = report;
            }

            public void Report(string value)
            {
                _report(value);
            }
        }
    }
}
