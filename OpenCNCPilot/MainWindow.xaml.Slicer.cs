using HelixToolkit.Wpf;
using OpenCNCPilot.Util;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpenCNCPilot
{
	partial class MainWindow
	{
		private bool _slicerMode = false;       // selection enabled (camera locked)
		private bool _slicerDragging = false;   // rubber-band drag in progress
		private Point _slicerDragStart;
		private Rect _slicerScreenRect = Rect.Empty;
		private List<string> _slicerResult = new List<string>();

		// remember camera settings so "Stop Selecting" can restore them
		private bool _slicerSavedRotation = true;
		private bool _slicerSavedPan = true;
		private bool _slicerSavedOrthographic = false;

		private void ButtonSlicerActivate_Click(object sender, RoutedEventArgs e)
		{
			if (!ToolPath.ContainsMotion)
			{
				MessageBox.Show("Load a g-code file first, then activate the slicer.", "Slicer",
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			_slicerMode = true;

			// lay the viewport flat (top-down) and switch to orthographic for accurate selection
			ButtonLayFlatViewport_Click(null, null);
			_slicerSavedOrthographic = viewport.Orthographic;
			_slicerSavedRotation = viewport.IsRotationEnabled;
			_slicerSavedPan = viewport.IsPanEnabled;
			viewport.Orthographic = true;
			viewport.IsRotationEnabled = false;
			viewport.IsPanEnabled = false;

			SlicerSelectionRect.Visibility = Visibility.Collapsed;
			SlicerOverlay.Visibility = Visibility.Visible;
			LabelSlicerStatus.Text = "Selecting: drag a rectangle over the toolpath.";
			LabelSlicerStatus.Foreground = System.Windows.Media.Brushes.Green;
		}

		private void ButtonSlicerStop_Click(object sender, RoutedEventArgs e)
		{
			ExitSlicerSelection();
			LabelSlicerStatus.Text = "Selection stopped.";
			LabelSlicerStatus.Foreground = System.Windows.Media.Brushes.Gray;
		}

		private void ExitSlicerSelection()
		{
			_slicerMode = false;
			_slicerDragging = false;

			if (viewport.IsMouseCaptured)
				viewport.ReleaseMouseCapture();

			viewport.IsRotationEnabled = _slicerSavedRotation;
			viewport.IsPanEnabled = _slicerSavedPan;
			viewport.Orthographic = _slicerSavedOrthographic;

			SlicerSelectionRect.Visibility = Visibility.Collapsed;
			SlicerOverlay.Visibility = Visibility.Collapsed;
		}

		private void Viewport_SlicerMouseDown(object sender, MouseButtonEventArgs e)
		{
			if (!_slicerMode)
				return;

			_slicerDragging = true;
			_slicerDragStart = e.GetPosition(viewport);

			Canvas.SetLeft(SlicerSelectionRect, _slicerDragStart.X);
			Canvas.SetTop(SlicerSelectionRect, _slicerDragStart.Y);
			SlicerSelectionRect.Width = 0;
			SlicerSelectionRect.Height = 0;
			SlicerSelectionRect.Visibility = Visibility.Visible;

			viewport.CaptureMouse();
			e.Handled = true;
		}

		private void Viewport_SlicerMouseMove(object sender, MouseEventArgs e)
		{
			if (!_slicerMode || !_slicerDragging)
				return;

			UpdateSelectionRect(e.GetPosition(viewport));
			e.Handled = true;
		}

		private void Viewport_SlicerMouseUp(object sender, MouseButtonEventArgs e)
		{
			if (!_slicerMode || !_slicerDragging)
				return;

			_slicerDragging = false;

			if (viewport.IsMouseCaptured)
				viewport.ReleaseMouseCapture();

			UpdateSelectionRect(e.GetPosition(viewport));
			e.Handled = true;

			if (_slicerScreenRect.Width < 3 || _slicerScreenRect.Height < 3)
				return; // ignore accidental clicks

			RunSlicer();
		}

		private void UpdateSelectionRect(Point current)
		{
			double x = System.Math.Min(current.X, _slicerDragStart.X);
			double y = System.Math.Min(current.Y, _slicerDragStart.Y);
			double w = System.Math.Abs(current.X - _slicerDragStart.X);
			double h = System.Math.Abs(current.Y - _slicerDragStart.Y);

			_slicerScreenRect = new Rect(x, y, w, h);

			Canvas.SetLeft(SlicerSelectionRect, x);
			Canvas.SetTop(SlicerSelectionRect, y);
			SlicerSelectionRect.Width = w;
			SlicerSelectionRect.Height = h;
		}

		/// <summary>
		/// Region predicate handed to the slicer: projects a world point to the screen
		/// (perspective-correct) and tests it against the dragged rectangle.
		/// </summary>
		private bool SlicerPointInSelection(Vector3 worldPoint)
		{
			Point screen = viewport.Viewport.Point3DtoPoint2D(worldPoint.ToPoint3D());

			if (double.IsNaN(screen.X) || double.IsNaN(screen.Y))
				return false;

			return _slicerScreenRect.Contains(screen);
		}

		private void RunSlicer()
		{
			double safeZ = Properties.Settings.Default.SlicerSafeZ;
			double segment = Properties.Settings.Default.SlicerSegmentLength;
			double plunge = Properties.Settings.Default.SlicerPlungeFeed;

			_slicerResult = ToolPath.SliceRegion(SlicerPointInSelection, segment, safeZ, plunge);

			TextBoxSlicerResult.Text = string.Join("\r\n", _slicerResult);

			int moves = 0;
			foreach (string line in _slicerResult)
				if (line.StartsWith("G1"))
					moves++;

			if (moves == 0)
			{
				LabelSlicerStatus.Text = "No toolpath inside the selection. Try again.";
				LabelSlicerStatus.Foreground = System.Windows.Media.Brushes.DarkOrange;
			}
			else
			{
				LabelSlicerStatus.Text = $"Sliced {moves} cutting moves. Drag again to reselect.";
				LabelSlicerStatus.Foreground = System.Windows.Media.Brushes.Green;
			}
		}

		private void ButtonSlicerSave_Click(object sender, RoutedEventArgs e)
		{
			if (_slicerResult.Count == 0)
			{
				MessageBox.Show("Nothing to save yet – select a region first.", "Slicer",
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			var dialog = new Microsoft.Win32.SaveFileDialog()
			{
				Filter = Constants.FileFilterGCode,
				FileName = "sliced.gcode"
			};

			if (dialog.ShowDialog() == true)
			{
				try
				{
					System.IO.File.WriteAllLines(dialog.FileName, _slicerResult);
				}
				catch (System.Exception ex)
				{
					MessageBox.Show(ex.Message, "Save failed", MessageBoxButton.OK, MessageBoxImage.Warning);
				}
			}
		}

		private void ButtonSlicerLoad_Click(object sender, RoutedEventArgs e)
		{
			if (_slicerResult.Count == 0)
			{
				MessageBox.Show("Nothing to load yet – select a region first.", "Slicer",
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			if (machine.Mode == Communication.Machine.OperatingMode.SendFile)
			{
				MessageBox.Show("Can't change the file while it is running.", "Slicer",
					MessageBoxButton.OK, MessageBoxImage.Information);
				return;
			}

			// stop selecting first so the camera is usable again, then load for playback
			ExitSlicerSelection();
			machine.SetFile(_slicerResult.ToArray());
			CurrentFileName = "sliced.gcode";
		}
	}
}
