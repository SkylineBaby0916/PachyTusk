// PachyTusk. Licensed under the GNU General Public License v3 or later.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Eto.Drawing;
using Eto.Forms;
using PachyTusk.Engine.Result;
using PachyTusk.Synthesis;

namespace PachyTusk.Grasshopper.Editor
{
    public sealed class DirectivityEditor : Dialog<bool>
    {
        public const int UndoSteps = 20;

        private const int ColumnWidth = 400;
        private const int Gap = 8;
        private const int TightGap = 4;
        private const int BarHeight = 26;
        private const int SphereHeight = 380;
        private const int BandHeight = 40;
        private const int MapHeight = 268;
        private const int SideWidth = 360;
        private const int LabelWidth = 106;
        private const int InputX = LabelWidth + 6;
        private const int BoxWidth = 72;
        private const int BoxHeight = 24;
        private const int PresetHeight = 28;
        private const int MapButtonWidth = 136;
        private const int FootWidth = 88;
        private const int FootHeight = 28;
        private const int FootGap = 6;
        private const int TitleHeight = 22;
        private const int NoteHeight = 16;
        private const int UnitWidth = 24;
        private const int SecondLabelWidth = 52;
        private const int FullWidth = 2 * ColumnWidth + Gap;
        private const int InnerWidth = FullWidth + 2 * Gap + SideWidth;
        private const int PlaneHeight = SphereHeight - 2 * BandHeight - TightGap - TightGap;
        private const int TopHeight = SphereHeight + TightGap + BarHeight;
        private const int MapY = TopHeight + Gap;
        private const int MapBottom = MapY + MapHeight;

        private static readonly CultureInfo _invariant = CultureInfo.InvariantCulture;

        public readonly EditorState State;

        private readonly SphereView _sphere;
        private readonly PlaneView _plane;
        private readonly MapView _map;
        private readonly Drawable _sphereCanvas = new Drawable();
        private readonly Drawable _planeCanvas = new Drawable();
        private readonly Drawable _mapCanvas = new Drawable();
        private readonly List<string> _undo = new List<string>();
        private readonly List<string> _redo = new List<string>();
        private readonly FlatButton _undoButton = new FlatButton("Undo");
        private readonly FlatButton _redoButton = new FlatButton("Redo");
        private readonly List<FlatButton> _bandButtons = new List<FlatButton>();
        private readonly List<FlatButton> _viewButtons = new List<FlatButton>();
        private readonly List<FlatButton> _planeButtons = new List<FlatButton>();
        private readonly List<FlatButton> _mapButtons = new List<FlatButton>();
        private NumericStepper _gain;
        private NumericStepper _horizontalDivisions;
        private NumericStepper _verticalDivisions;
        private NumericStepper _selectedValue;
        private Label _countLabel;
        private Label _selectionLabel;
        private DropDown _stepDropDown;
        private GridView _channelsGrid;
        private PointF _dragStart;
        private double _dragYawDeg;
        private double _dragPitchDeg;
        private bool _isDraggingSphere;
        private bool _hasDragMoved;
        private int _planeDragIndex = -1;
        private bool _hasPlaneMoved;
        private Dictionary<int, double> _planeStartValues;
        private bool _isUpdating;
        private bool _isEditOpen;

        // -- [EDT-02] Construct directivity editor window -------------------------------------- --
        // Initializes view controllers, mouse handlers, keyboard shortcuts, and fixed UI layout.
        public DirectivityEditor(EditorState state, string title)
        {
            State = state;
            State.UpdateLayout();
            _sphere = new SphereView(State);
            _plane = new PlaneView(State);
            _map = new MapView(State);
            Title = title;
            Resizable = false;
            Padding = Gap;
            BackgroundColor = EditorLook.Window;
            WireSphere();
            WirePlane();
            WireMap();
            _undoButton.Click += (sender, args) => Undo();
            _redoButton.Click += (sender, args) => Redo();
            KeyDown += (sender, args) =>
            {
                if (args.Key == Keys.Escape)
                {
                    Close(false);
                    args.Handled = true;
                    return;
                }

                if (args.Modifiers != Keys.Control || IsTextFocused())
                {
                    return;
                }

                if (args.Key == Keys.Z)
                {
                    Undo();
                    args.Handled = true;
                }
                else if (args.Key == Keys.Y)
                {
                    Redo();
                    args.Handled = true;
                }
            };

            PixelLayout root = BuildLayout();
            Content = root;
            ClientSize = new Size(root.Width + 2 * Gap, root.Height + 2 * Gap);
            Shown += (sender, args) => RefreshAll();
        }

        // -- [EDT-03] Draw border frame around view canvas ------------------------------------- --
        // Draws a one-pixel neutral frame around an editor view Drawable during paint events.
        private static void WireFrame(Drawable drawable)
        {
            drawable.Paint += (sender, args) =>
                args.Graphics.DrawRectangle(
                    new Pen(EditorLook.Frame, 1),
                    0.5f,
                    0.5f,
                    drawable.Width - 1,
                    drawable.Height - 1);
        }

        private static FlatButton CreateFlatButton(string text, Action onClick)
        {
            FlatButton button = new FlatButton(text);
            button.Click += (sender, args) => onClick();
            return button;
        }

        // -- [EDT-04] Create fixed-size editor label ------------------------------------------- --
        // Constructs a vertically centered Eto Label with explicit size and foreground color.
        private static Label CreateLabel(string text, int width, int height, Color color)
        {
            return new Label
            {
                Text = text,
                Size = new Size(width, height),
                TextColor = color,
                VerticalAlignment = VerticalAlignment.Center,
            };
        }

        // -- [EDT-05] Lay out equal-width button grid ------------------------------------------ --
        // Arranges flat buttons into rows of fixed column counts filling the total width cleanly.
        private static PixelLayout CreateButtonGrid(
            IList<FlatButton> buttons,
            int columns,
            int totalWidth,
            int rowHeight)
        {
            int available = totalWidth - TightGap * (columns - 1);
            int rows = (buttons.Count + columns - 1) / columns;
            PixelLayout grid = new PixelLayout
            {
                Size = new Size(totalWidth, rows * rowHeight + (rows - 1) * TightGap),
            };
            for (int i = 0, x = 0; i < buttons.Count; i++)
            {
                int col = i % columns;
                int width = available / columns + (col < available % columns ? 1 : 0);
                if (col == 0)
                {
                    x = 0;
                }

                buttons[i].Size = new Size(width, rowHeight);
                grid.Add(buttons[i], x, i / columns * (rowHeight + TightGap));
                x += width + TightGap;
            }

            return grid;
        }

        // -- [EDT-06] Create configured numeric stepper ---------------------------------------- --
        // Builds a bounded NumericStepper control with specified step size and decimal places.
        private static NumericStepper CreateStepper(
            double min,
            double max,
            double increment,
            int decimalPlaces,
            double initialValue)
        {
            return new NumericStepper
            {
                MinValue = min,
                MaxValue = max,
                Increment = increment,
                DecimalPlaces = decimalPlaces,
                Value = initialValue,
            };
        }

        private bool IsTextFocused()
        {
            Control[] inputs = { _gain, _selectedValue, _horizontalDivisions, _verticalDivisions };
            return inputs.Any(control => control != null && control.HasFocus);
        }

        // -- [EDT-07] Assemble editor window layout -------------------------------------------- --
        // Places sphere, band buttons, plane view, heat map, mode settings panel, and footer bar.
        private PixelLayout BuildLayout()
        {
            PixelLayout root = new PixelLayout();
            _sphereCanvas.Size = new Size(ColumnWidth, SphereHeight);
            _planeCanvas.Size = new Size(ColumnWidth, PlaneHeight);
            _mapCanvas.Size = new Size(FullWidth, MapHeight);
            foreach ((string name, double yawDeg, double pitchDeg) in SphereView.Views)
            {
                _viewButtons.Add(CreateFlatButton(name, () =>
                {
                    State.ViewYawDeg = yawDeg;
                    State.ViewPitchDeg = pitchDeg;
                    RefreshButtons();
                    _sphereCanvas.Invalidate();
                }));
            }

            for (int b = 0; b < Bands.Count; b++)
            {
                int bandIndex = b;
                FlatButton button = CreateFlatButton(string.Empty, () => ClickBand(bandIndex));
                button.BandColor = EditorLook.BandColors[b];
                _bandButtons.Add(button);
            }

            root.Add(_sphereCanvas, 0, 0);
            root.Add(CreateButtonGrid(_viewButtons, 4, ColumnWidth, BarHeight), 0, SphereHeight + TightGap);
            root.Add(CreateButtonGrid(_bandButtons, 4, ColumnWidth, BandHeight), ColumnWidth + Gap, 0);
            root.Add(_planeCanvas, ColumnWidth + Gap, SphereHeight - PlaneHeight);
            if (State.SourceMode)
            {
                for (int i = 0; i < 3; i++)
                {
                    int planeIndex = i;
                    _planeButtons.Add(CreateFlatButton(EditorState.PlaneNames[i], () =>
                    {
                        State.Plane = planeIndex;
                        RefreshAll();
                    }));
                }

                PixelLayout planeBar = CreateButtonGrid(_planeButtons, 3, ColumnWidth, BarHeight);
                root.Add(planeBar, ColumnWidth + Gap, SphereHeight + TightGap);
            }

            root.Add(_mapCanvas, 0, MapY);
            int leftHeight = MapBottom;
            if (!State.SourceMode)
            {
                (string Text, bool All)[] modes = { ("Selected channel", false), ("All channels", true) };
                foreach ((string text, bool all) in modes)
                {
                    _mapButtons.Add(CreateFlatButton(text, () =>
                    {
                        State.MapAllChannels = all;
                        RefreshAll();
                    }));
                }

                for (int i = 0; i < _mapButtons.Count; i++)
                {
                    _mapButtons[i].Size = new Size(MapButtonWidth, BarHeight);
                    root.Add(_mapButtons[i], i * (MapButtonWidth + TightGap), MapBottom + TightGap);
                }

                leftHeight += TightGap + BarHeight;
            }

            Panel divider = new Panel { Size = new Size(1, leftHeight), BackgroundColor = EditorLook.Divider };
            root.Add(divider, FullWidth + Gap, 0);
            root.Add(State.SourceMode ? BuildSourcePanel() : BuildReceiverPanel(), FullWidth + 2 * Gap, 0);

            FlatButton[] footer =
            {
                CreateFlatButton("Import...", ImportFile),
                CreateFlatButton("Export...", ExportFile),
                _undoButton,
                _redoButton,
                CreateFlatButton("Apply", () => Close(true)),
                CreateFlatButton("Cancel", () => Close(false)),
            };
            for (int i = 0; i < footer.Length; i++)
            {
                footer[i].Size = new Size(FootWidth, FootHeight);
                int x = i < 4
                    ? i * (FootWidth + FootGap)
                    : InnerWidth - (footer.Length - i) * (FootWidth + FootGap) + FootGap;
                root.Add(footer[i], x, leftHeight + Gap);
            }

            root.Size = new Size(InnerWidth, leftHeight + Gap + FootHeight);
            return root;
        }

        // -- [EDT-08] Build gain input row ----------------------------------------------------- --
        // Adds the overall source gain stepper with undo coalescing across typed edits.
        private void AddGainRow(SettingsRows rows)
        {
            _gain = CreateStepper(-200, 200, 0.5, 1, 0);
            _gain.LostFocus += (sender, args) => _isEditOpen = false;
            _gain.ValueChanged += (sender, args) =>
            {
                if (_isUpdating)
                {
                    return;
                }

                BeginEdit();
                State.Source.SetGain(_gain.Value);
            };
            rows.AddField("Gain", _gain, "dB");
        }

        // -- [EDT-09] Build directivity preset grid -------------------------------------------- --
        // Creates three-column preset buttons that overwrite enabled bands and push undo state.
        private void AddPresets(SettingsRows rows, IEnumerable<string> names)
        {
            List<FlatButton> buttons = names
                .Select(name => CreateFlatButton(name, () =>
                {
                    PushSnapshot();
                    if (State.SourceMode)
                    {
                        State.Source.Preset(name, State.ActiveBands);
                    }
                    else
                    {
                        State.Receiver.Preset(name, State.ActiveBands);
                    }

                    RefreshAll();
                }))
                .ToList();
            PixelLayout grid = CreateButtonGrid(buttons, 3, SideWidth, PresetHeight);
            rows.AddBlock(grid, grid.Height);
        }

        // -- [EDT-10] Build selected point editor row ------------------------------------------ --
        // Adds the selected point level stepper and coordinate label with optional action button.
        private void AddSelectedRow(SettingsRows rows, Control button = null)
        {
            _selectionLabel = CreateLabel(string.Empty, 0, 0, EditorLook.Muted);
            _selectedValue = CreateStepper(DecibelScale.FloorDb, DecibelScale.MaxDb, 0.5, 1, 0);
            _selectedValue.LostFocus += (sender, args) => _isEditOpen = false;
            _selectedValue.ValueChanged += (sender, args) =>
            {
                if (_isUpdating || State.Selected < 0)
                {
                    return;
                }

                BeginEdit();
                if (State.SourceMode)
                {
                    State.Source.Set(State.ActiveBands, State.Selected, _selectedValue.Value);
                }
                else
                {
                    State.Receiver.Set(State.ActiveBands, State.Selected, _selectedValue.Value);
                }

                RefreshViews();
            };
            rows.AddField("Selected point", _selectedValue, "dB", button);
            rows.AddSpace(TightGap);
            rows.AddNote(_selectionLabel);
        }

        // -- [EDT-11] Build division stepper controls ------------------------------------------ --
        // Adds H/V grid division steppers that resample source grids or update receiver layouts.
        private void AddDistributionSection(SettingsRows rows)
        {
            _horizontalDivisions = CreateStepper(1, Directions.MaxDivisions, 1, 0, 1);
            _verticalDivisions = CreateStepper(1, Directions.MaxDivisions, 1, 0, 1);
            _countLabel = CreateLabel(string.Empty, 0, 0, EditorLook.Muted);
            EventHandler<EventArgs> onChanged = (sender, args) =>
            {
                if (_isUpdating)
                {
                    return;
                }

                PushSnapshot();
                int horizontal = (int)_horizontalDivisions.Value;
                int vertical = (int)_verticalDivisions.Value;
                if (State.SourceMode)
                {
                    State.Source.Resample(horizontal, vertical);
                    State.Selected = -1;
                }
                else
                {
                    State.Receiver.SetDivisions(horizontal, vertical);
                    State.UpdateLayout();
                }

                RefreshAll();
            };
            _horizontalDivisions.ValueChanged += onChanged;
            _verticalDivisions.ValueChanged += onChanged;
            rows.AddTitle("Distribution");
            rows.AddSpace(Gap);
            rows.AddPair("Horizontal", _horizontalDivisions, "Vertical", _verticalDivisions);
            rows.AddSpace(TightGap);
            rows.AddNote(_countLabel);
        }

        // -- [EDT-12] Build DIR-S side settings panel ------------------------------------------ --
        // Composes source gain, presets, selected point with Apply to ring, and grid divisions.
        private Control BuildSourcePanel()
        {
            SettingsRows rows = new SettingsRows();
            FlatButton ringButton = CreateFlatButton("Apply to ring", () =>
            {
                if (State.Selected < 0)
                {
                    return;
                }

                PushSnapshot();
                State.Source.ApplyToRing(State.ActiveBands, State.Selected);
                RefreshAll();
            });
            ringButton.Size = new Size(104, BarHeight);
            rows.AddTitle("Source");
            rows.AddSpace(Gap);
            AddGainRow(rows);
            rows.AddSpace(Gap);
            AddPresets(rows, DirectivityPresets.SourceNames);
            rows.AddSpace(Gap);
            AddSelectedRow(rows, ringButton);
            rows.AddSpace(2 * Gap);
            AddDistributionSection(rows);
            return rows.Finish(MapBottom);
        }

        // -- [EDT-13] Build DIR-R side settings panel ------------------------------------------ --
        // Composes polar step selector, presets, selected angle, channel divisions, and table.
        private Control BuildReceiverPanel()
        {
            SettingsRows rows = new SettingsRows();
            _stepDropDown = new DropDown();
            foreach (int stepValue in ReceiverShape.Steps)
            {
                _stepDropDown.Items.Add(stepValue.ToString(_invariant));
            }

            _stepDropDown.SelectedIndexChanged += (sender, args) =>
            {
                if (_isUpdating)
                {
                    return;
                }

                PushSnapshot();
                State.Receiver.Resample(ReceiverShape.Steps[_stepDropDown.SelectedIndex]);
                State.Selected = -1;
                RefreshAll();
            };

            _channelsGrid = new GridView { ShowHeader = true };
            (string Header, int Index)[] columns =
            {
                ("No.", 0),
                ("Name", 1),
                ("Azimuth (deg)", 2),
                ("Elevation (deg)", 3),
            };
            foreach ((string header, int index) in columns)
            {
                int colIndex = index;
                _channelsGrid.Columns.Add(new GridColumn
                {
                    HeaderText = header,
                    DataCell = new TextBoxCell { Binding = Binding.Delegate<string[], string>(row => row[colIndex]) },
                    Width = colIndex == 0 ? 44 : colIndex == 1 ? 96 : 100,
                    Expand = colIndex == 3,
                });
            }

            _channelsGrid.SelectionChanged += (sender, args) =>
            {
                if (_isUpdating || _channelsGrid.SelectedRow < 0)
                {
                    return;
                }

                State.SelectedChannel = _channelsGrid.SelectedRow;
                RefreshViews();
            };

            rows.AddTitle("Receiver");
            rows.AddSpace(Gap);
            rows.AddField("Points divisions", _stepDropDown, "deg");
            rows.AddSpace(Gap);
            AddPresets(rows, DirectivityPresets.ReceiverNames);
            rows.AddSpace(Gap);
            AddSelectedRow(rows);
            rows.AddSpace(2 * Gap);
            AddDistributionSection(rows);
            rows.AddSpace(2 * Gap);
            rows.AddTitle("Channel list");
            rows.AddSpace(Gap);
            _channelsGrid.Size = new Size(SideWidth, MapBottom - rows.Y);
            rows.AddBlock(_channelsGrid, MapBottom - rows.Y);
            return rows.Finish(MapBottom + TightGap + BarHeight);
        }

        // -- [EDT-14] Toggle octave band selection state --------------------------------------- --
        // Cycles a clicked band between off, on, and active while keeping at least one band on.
        private void ClickBand(int band)
        {
            if (!State.On[band])
            {
                State.On[band] = true;
                State.Active = band;
            }
            else if (State.Active != band)
            {
                State.Active = band;
            }
            else if (State.ActiveBands.Count() > 1)
            {
                State.On[band] = false;
                State.Active = State.ActiveBands.Last();
            }

            RefreshAll();
        }

        // -- [EDT-15] Wire sphere view mouse interactions -------------------------------------- --
        // Connects sphere painting, drag rotation, and click selection of points or channels.
        private void WireSphere()
        {
            _sphereCanvas.Paint += (sender, args) =>
                _sphere.Draw(args.Graphics, _sphereCanvas.Width, _sphereCanvas.Height);
            WireFrame(_sphereCanvas);
            _sphereCanvas.MouseDown += (sender, args) =>
            {
                _isDraggingSphere = true;
                _hasDragMoved = false;
                _dragStart = args.Location;
                _dragYawDeg = State.ViewYawDeg;
                _dragPitchDeg = State.ViewPitchDeg;
            };
            _sphereCanvas.MouseMove += (sender, args) =>
            {
                if (!_isDraggingSphere)
                {
                    return;
                }

                if (Math.Abs(args.Location.X - _dragStart.X) + Math.Abs(args.Location.Y - _dragStart.Y) > 3)
                {
                    _hasDragMoved = true;
                }

                if (!_hasDragMoved)
                {
                    return;
                }

                State.ViewYawDeg = _dragYawDeg + (args.Location.X - _dragStart.X) * 0.5;
                double nextPitchDeg = _dragPitchDeg + (args.Location.Y - _dragStart.Y) * 0.5;
                State.ViewPitchDeg = Math.Max(-89, Math.Min(89, nextPitchDeg));
                RefreshButtons();
                _sphereCanvas.Invalidate();
            };
            _sphereCanvas.MouseUp += (sender, args) =>
            {
                if (!_isDraggingSphere)
                {
                    return;
                }

                _isDraggingSphere = false;
                if (_hasDragMoved)
                {
                    return;
                }

                int picked = _sphere.Pick(args.Location.X, args.Location.Y);
                if (picked < 0)
                {
                    return;
                }

                if (State.SourceMode)
                {
                    State.Selected = picked;
                }
                else
                {
                    State.SelectedChannel = picked;
                }

                RefreshAll();
            };
        }

        // -- [EDT-16] Wire plane view drag editing --------------------------------------------- --
        // Connects plane painting, point picking, and radial drag editing across enabled bands.
        private void WirePlane()
        {
            _planeCanvas.Paint += (sender, args) =>
                _plane.Draw(args.Graphics, _planeCanvas.Width, _planeCanvas.Height);
            WireFrame(_planeCanvas);
            _planeCanvas.MouseDown += (sender, args) =>
            {
                int picked = _plane.Pick(args.Location.X, args.Location.Y);
                if (picked < 0)
                {
                    return;
                }

                State.Selected = picked;
                _planeDragIndex = picked;
                _hasPlaneMoved = false;
                _planeStartValues = State.ActiveBands.ToDictionary(
                    band => band,
                    band => State.SourceMode
                        ? State.Source.PointsDb[band][picked]
                        : State.Receiver.PolarDb[band][picked]);
                RefreshAll();
            };
            _planeCanvas.MouseMove += (sender, args) =>
            {
                if (_planeDragIndex < 0)
                {
                    return;
                }

                double deltaDb = _plane.DragDb(_planeDragIndex, args.Location.X, args.Location.Y)
                    - _planeStartValues[State.Active];
                if (!_hasPlaneMoved)
                {
                    if (deltaDb == 0)
                    {
                        return;
                    }

                    PushSnapshot();
                    _hasPlaneMoved = true;
                }

                Dictionary<int, double> updated = _planeStartValues.ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value + deltaDb);
                if (State.SourceMode)
                {
                    State.Source.SetEach(updated, _planeDragIndex);
                }
                else
                {
                    State.Receiver.SetEach(updated, _planeDragIndex);
                }

                RefreshViews();
                UpdateSelection();
            };
            _planeCanvas.MouseUp += (sender, args) =>
            {
                if (_planeDragIndex >= 0)
                {
                    _planeDragIndex = -1;
                    RefreshAll();
                }
            };
        }

        // -- [EDT-17] Wire heat map click picking ---------------------------------------------- --
        // Connects heat map painting and click selection of source points or receiver channels.
        private void WireMap()
        {
            _mapCanvas.Paint += (sender, args) => _map.Draw(args.Graphics, _mapCanvas.Width, _mapCanvas.Height);
            WireFrame(_mapCanvas);
            _mapCanvas.MouseDown += (sender, args) =>
            {
                int picked = _map.Pick(args.Location.X, args.Location.Y, _mapCanvas.Width, _mapCanvas.Height);
                if (picked < 0)
                {
                    return;
                }

                if (State.SourceMode)
                {
                    State.Selected = picked;
                }
                else
                {
                    State.SelectedChannel = picked;
                }

                RefreshAll();
            };
        }

        private void RefreshViews()
        {
            _sphereCanvas.Invalidate();
            _planeCanvas.Invalidate();
            _mapCanvas.Invalidate();
        }

        // -- [EDT-18] Synchronize editor button highlights ------------------------------------- --
        // Updates band, camera view, plane, map mode, and Undo/Redo button visual states.
        private void RefreshButtons()
        {
            for (int b = 0; b < Bands.Count; b++)
            {
                _bandButtons[b].State = !State.On[b]
                    ? FlatButton.Mode.BandOff
                    : b == State.Active
                        ? FlatButton.Mode.BandActive
                        : FlatButton.Mode.BandOn;
            }

            for (int i = 0; i < _viewButtons.Count; i++)
            {
                (string Name, double YawDeg, double PitchDeg) view = SphereView.Views[i];
                bool isMatch = Math.Abs(State.ViewYawDeg - view.YawDeg) < 1e-9
                    && Math.Abs(State.ViewPitchDeg - view.PitchDeg) < 1e-9;
                _viewButtons[i].State = isMatch ? FlatButton.Mode.Selected : FlatButton.Mode.Normal;
            }

            for (int i = 0; i < _planeButtons.Count; i++)
            {
                _planeButtons[i].State = i == State.Plane ? FlatButton.Mode.Selected : FlatButton.Mode.Normal;
            }

            for (int i = 0; i < _mapButtons.Count; i++)
            {
                _mapButtons[i].State = (i == 1) == State.MapAllChannels
                    ? FlatButton.Mode.Selected
                    : FlatButton.Mode.Normal;
            }

            _undoButton.Enabled = _undo.Count > 0;
            _redoButton.Enabled = _redo.Count > 0;
        }

        // -- [EDT-19] Refresh selected point display ------------------------------------------- --
        // Updates the selected point coordinate text and numeric stepper value without re-entry.
        private void UpdateSelection()
        {
            _isUpdating = true;
            int selected = State.Selected;
            if (selected < 0)
            {
                _selectionLabel.Text = "none";
                _selectedValue.Enabled = false;
            }
            else if (State.SourceMode)
            {
                GridPoint point = State.Source.Points()[selected];
                _selectionLabel.Text = $"azimuth {point.AzimuthDeg.ToString("0.#", _invariant)} deg, "
                    + $"elevation {point.ElevationDeg.ToString("0.#", _invariant)} deg";
                _selectedValue.Enabled = true;
                _selectedValue.Value = State.Source.PointsDb[State.Active][selected];
            }
            else
            {
                _selectionLabel.Text = $"{State.Receiver.Angles()[selected].ToString(_invariant)} deg";
                _selectedValue.Enabled = true;
                _selectedValue.Value = State.Receiver.PolarDb[State.Active][selected];
            }

            _isUpdating = false;
        }

        // -- [EDT-20] Refresh all editor controls and views ------------------------------------ --
        // Recomputes DI labels, refreshes steppers and channel table, and invalidates all views.
        private void RefreshAll()
        {
            _isUpdating = true;
            for (int b = 0; b < Bands.Count; b++)
            {
                double di = State.SourceMode ? State.Source.DirectivityIndex(b) : State.Receiver.DirectivityIndex(b);
                _bandButtons[b].Text = $"{Bands.Name(b)}\nDI {di.ToString("0.0", _invariant)}";
            }

            if (State.SourceMode)
            {
                SourceShape source = State.Source;
                _gain.Value = source.GainDb;
                _horizontalDivisions.Value = source.Horizontal;
                _verticalDivisions.Value = source.Vertical;
                _countLabel.Text = $"{source.Points().Count} points";
            }
            else
            {
                ReceiverShape receiver = State.Receiver;
                _horizontalDivisions.Value = receiver.Horizontal;
                _verticalDivisions.Value = receiver.Vertical;
                _stepDropDown.SelectedIndex = Array.IndexOf(ReceiverShape.Steps, receiver.Step);
                IReadOnlyList<Channel> channels = State.Layout.Channels;
                _countLabel.Text = $"{channels.Count} channels";
                _channelsGrid.DataStore = channels
                    .Select((channel, index) => new[]
                    {
                        (index + 1).ToString(_invariant),
                        channel.Name,
                        channel.AzimuthDeg.ToString("0.0", _invariant),
                        channel.ElevationDeg.ToString("0.0", _invariant),
                    })
                    .ToList();
                _channelsGrid.SelectedRow = State.SelectedChannel < channels.Count ? State.SelectedChannel : -1;
            }

            _isUpdating = false;
            UpdateSelection();
            RefreshButtons();
            RefreshViews();
        }

        private string CaptureSnapshot()
        {
            return State.SourceMode ? State.Source.ToStorage() : State.Receiver.ToStorage();
        }

        // -- [EDT-21] Restore directivity snapshot --------------------------------------------- --
        // Deserializes an undo/redo snapshot and clears selection if indices are out of bounds.
        private void RestoreSnapshot(string snapshot)
        {
            if (State.SourceMode)
            {
                State.Source = SourceShape.FromStorage(snapshot);
                if (State.Selected >= State.Source.Points().Count)
                {
                    State.Selected = -1;
                }
            }
            else
            {
                State.Receiver = ReceiverShape.FromStorage(snapshot);
                State.UpdateLayout();
                if (State.Selected >= State.Receiver.Angles().Length)
                {
                    State.Selected = -1;
                }
            }
        }

        // -- [EDT-22] Begin coalesced typed edit ----------------------------------------------- --
        // Captures one undo snapshot when a numeric box begins receiving typed changes.
        private void BeginEdit()
        {
            if (!_isEditOpen)
            {
                PushSnapshot();
                _isEditOpen = true;
            }
        }

        // -- [EDT-23] Push current state to undo stack ----------------------------------------- --
        // Records a bounded undo snapshot, clears redo history, and updates button enablement.
        private void PushSnapshot()
        {
            string snapshot = CaptureSnapshot();
            if (_undo.Count > 0 && _undo[_undo.Count - 1] == snapshot)
            {
                return;
            }

            _undo.Add(snapshot);
            if (_undo.Count > UndoSteps)
            {
                _undo.RemoveAt(0);
            }

            _redo.Clear();
            _undoButton.Enabled = true;
            _redoButton.Enabled = false;
        }

        // -- [EDT-24] Undo last directivity edit ----------------------------------------------- --
        // Pushes current state to redo, restores the latest undo snapshot, and refreshes UI.
        private void Undo()
        {
            if (_undo.Count == 0)
            {
                return;
            }

            _isEditOpen = false;
            _redo.Add(CaptureSnapshot());
            RestoreSnapshot(_undo[_undo.Count - 1]);
            _undo.RemoveAt(_undo.Count - 1);
            RefreshAll();
        }

        // -- [EDT-25] Redo undone directivity edit --------------------------------------------- --
        // Pushes current state to undo, restores the latest redo snapshot, and refreshes UI.
        private void Redo()
        {
            if (_redo.Count == 0)
            {
                return;
            }

            _isEditOpen = false;
            _undo.Add(CaptureSnapshot());
            RestoreSnapshot(_redo[_redo.Count - 1]);
            _redo.RemoveAt(_redo.Count - 1);
            RefreshAll();
        }

        // -- [EDT-26] Import directivity JSON file --------------------------------------------- --
        // Opens a JSON file dialog, validates the imported directivity, and records undo state.
        private void ImportFile()
        {
            OpenFileDialog dialog = new OpenFileDialog { Title = "Import" };
            dialog.Filters.Add(new FileFilter("JSON", ".json"));
            if (dialog.ShowDialog(this) != DialogResult.Ok)
            {
                return;
            }

            try
            {
                string json = File.ReadAllText(dialog.FileName);
                if (State.SourceMode)
                {
                    SourceShape imported = SourceShape.FromSpec(SourceDirectivitySpec.FromJson(json));
                    PushSnapshot();
                    State.Source = imported;
                }
                else
                {
                    ReceiverShape imported = ReceiverShape.FromSpec(ReceiverDirectivitySpec.FromJson(json));
                    PushSnapshot();
                    State.Receiver = imported;
                    State.UpdateLayout();
                }

                State.Selected = -1;
                RefreshAll();
            }
            catch (ArgumentException error)
            {
                MessageBox.Show(this, error.Message, MessageBoxType.Error);
            }
            catch (IOException error)
            {
                MessageBox.Show(this, $"JSON file: {error.Message}", MessageBoxType.Error);
            }
        }

        // -- [EDT-27] Export directivity JSON file --------------------------------------------- --
        // Opens a save dialog and writes the current source or receiver directivity to JSON.
        private void ExportFile()
        {
            SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Export",
                FileName = (State.SourceMode ? State.Source.Name : State.Receiver.Name) + ".json",
            };
            dialog.Filters.Add(new FileFilter("JSON", ".json"));
            if (dialog.ShowDialog(this) != DialogResult.Ok)
            {
                return;
            }

            string path = dialog.FileName;
            if (string.IsNullOrEmpty(Path.GetExtension(path)))
            {
                path += ".json";
            }

            string json = State.SourceMode ? State.Source.ToSpec().ToJson() : State.Receiver.ToSpec().ToJson();
            File.WriteAllText(path, json);
        }

        private sealed class SettingsRows
        {
            public readonly PixelLayout Panel = new PixelLayout();
            public int Y;

            public void AddSpace(int height)
            {
                Y += height;
            }

            // -- [EDT-28] Add bold section heading row ----------------------------------------- --
            // Places a bold section heading with a leading square marker onto the settings panel.
            public void AddTitle(string text)
            {
                Panel.Add(
                    new Label
                    {
                        Text = "\u25A0  " + text,
                        Font = SystemFonts.Bold(11),
                        TextColor = EditorLook.Ink,
                        Size = new Size(SideWidth, TitleHeight),
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                    0,
                    Y);
                Y += TitleHeight;
            }

            public void AddBlock(Control control, int height)
            {
                Panel.Add(control, 0, Y);
                Y += height;
            }

            // -- [EDT-29] Add labeled input field row ------------------------------------------ --
            // Places a label, 72-pixel input control, unit text, and optional trailing button.
            public void AddField(string label, Control input, string unit, Control button = null)
            {
                Panel.Add(CreateLabel(label, LabelWidth, BarHeight, EditorLook.Ink), 0, Y);
                input.Size = new Size(BoxWidth, BoxHeight);
                Panel.Add(input, InputX, Y + (BarHeight - BoxHeight) / 2);
                Panel.Add(CreateLabel(unit, UnitWidth, BarHeight, EditorLook.Ink), InputX + BoxWidth + 6, Y);
                if (button != null)
                {
                    Panel.Add(button, InputX + BoxWidth + 6 + UnitWidth + 6, Y);
                }

                Y += BarHeight;
            }

            // -- [EDT-30] Add paired horizontal-vertical inputs -------------------------------- --
            // Places two labeled numeric input boxes side by side on a single settings row.
            public void AddPair(string firstLabel, Control firstInput, string secondLabel, Control secondInput)
            {
                Panel.Add(CreateLabel(firstLabel, LabelWidth, BarHeight, EditorLook.Ink), 0, Y);
                firstInput.Size = new Size(BoxWidth, BoxHeight);
                Panel.Add(firstInput, InputX, Y + (BarHeight - BoxHeight) / 2);
                Label second = CreateLabel(secondLabel, SecondLabelWidth, BarHeight, EditorLook.Ink);
                Panel.Add(second, InputX + BoxWidth + 16, Y);
                secondInput.Size = new Size(BoxWidth, BoxHeight);
                Panel.Add(secondInput, InputX + BoxWidth + 16 + SecondLabelWidth, Y + (BarHeight - BoxHeight) / 2);
                Y += BarHeight;
            }

            public void AddNote(Label label)
            {
                label.Size = new Size(SideWidth - InputX, NoteHeight);
                Panel.Add(label, InputX, Y);
                Y += NoteHeight;
            }

            public PixelLayout Finish(int minHeight)
            {
                Panel.Size = new Size(SideWidth, Math.Max(minHeight, Y));
                return Panel;
            }
        }
    }
}
