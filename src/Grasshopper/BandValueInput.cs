// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System.Globalization;
using Grasshopper.GUI.Base;

namespace PachyTusk.Grasshopper
{
    internal sealed class BandValueInput : GH_TextBoxInputBase
    {
        private readonly BandComponent _band;
        private readonly int _index;

        public BandValueInput(BandComponent band, int index)
        {
            _band = band;
            _index = index;
        }

        // -- [GH-14] Commit typed BAND slider value -------------------------------------------- --
        // Parses invariant numeric input from the inline text box and updates the target band.
        protected override void HandleTextInputAccepted(string text)
        {
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                _band.SetValue(_index, value, true);
            }
        }
    }
}
