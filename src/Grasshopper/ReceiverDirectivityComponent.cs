// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Drawing;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using PachyTusk.Grasshopper.Editor;

namespace PachyTusk.Grasshopper
{
    public class ReceiverDirectivityComponent : DirectivityComponent
    {
        private const string StorageKey = "PachyTusk.ReceiverDirectivity";

        public ReceiverShape Shape = new ReceiverShape();

        public ReceiverDirectivityComponent()
            : base(
                "Receiver directivity",
                "DIR-R",
                "Receiver directivity and channels, drawn in the editor (double-click).")
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a13");

        protected override Bitmap Icon => Icons.Get("DIR-R");

        // -- [GH-36] Open receiver directivity editor ------------------------------------------ --
        // Launches the modal editor on a cloned receiver shape and saves changes on Apply.
        public override void OpenEditor()
        {
            EditorState state = new EditorState
            {
                SourceMode = false,
                Receiver = Shape.Clone(),
            };
            if (!ShowEditor(state, "Receiver directivity (DIR-R)"))
            {
                return;
            }

            RecordUndoEvent("Edit receiver directivity");
            Shape = state.Receiver;
            ExpireSolution(true);
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetString(StorageKey, Shape.ToStorage());
            return base.Write(writer);
        }

        // -- [GH-37] Read persisted receiver directivity --------------------------------------- --
        // Restores the saved receiver directivity shape from the Grasshopper document archive.
        public override bool Read(GH_IReader reader)
        {
            Shape = new ReceiverShape();
            if (reader.ItemExists(StorageKey))
            {
                Shape = ReceiverShape.FromStorage(reader.GetString(StorageKey));
            }

            return base.Read(reader);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Receiver directivity", "DR", "Receiver directivity (DIR-R).", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            dataAccess.SetData(0, Shape.ToSpec().Oriented(ReadOrientation(dataAccess)));
        }
    }
}
