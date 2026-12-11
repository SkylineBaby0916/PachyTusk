// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Drawing;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using PachyTusk.Grasshopper.Editor;

namespace PachyTusk.Grasshopper
{
    public class SourceDirectivityComponent : DirectivityComponent
    {
        private const string StorageKey = "PachyTusk.SourceDirectivity";

        public SourceShape Shape = new SourceShape();

        public SourceDirectivityComponent()
            : base("Source directivity", "DIR-S", "Source directivity, drawn in the editor (double-click).")
        {
        }

        public override Guid ComponentGuid => new Guid("3f1d2c10-6a1b-4b8e-9b7a-0c1e2d3f4a14");

        protected override Bitmap Icon => Icons.Get("DIR-S");

        // -- [GH-54] Open source directivity editor -------------------------------------------- --
        // Launches the modal editor on a cloned source shape and saves changes on Apply.
        public override void OpenEditor()
        {
            EditorState state = new EditorState
            {
                SourceMode = true,
                Source = Shape.Clone(),
            };
            if (!ShowEditor(state, "Source directivity (DIR-S)"))
            {
                return;
            }

            RecordUndoEvent("Edit source directivity");
            Shape = state.Source;
            ExpireSolution(true);
        }

        public override bool Write(GH_IWriter writer)
        {
            writer.SetString(StorageKey, Shape.ToStorage());
            return base.Write(writer);
        }

        // -- [GH-55] Read persisted source directivity ----------------------------------------- --
        // Restores the saved source directivity shape from the Grasshopper document archive.
        public override bool Read(GH_IReader reader)
        {
            Shape = new SourceShape();
            if (reader.ItemExists(StorageKey))
            {
                Shape = SourceShape.FromStorage(reader.GetString(StorageKey));
            }

            return base.Read(reader);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Source directivity", "DS", "Source directivity (DIR-S).", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess dataAccess)
        {
            dataAccess.SetData(0, Shape.ToSpec().Oriented(ReadOrientation(dataAccess)));
        }
    }
}
