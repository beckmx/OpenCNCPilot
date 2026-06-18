using OpenCNCPilot.Communication;
using OpenCNCPilot.GCode;
using System;
using System.Windows;

namespace OpenCNCPilot
{
	partial class MainWindow
	{
		private string _currentFileName = "";

		public string CurrentFileName
		{
			get => _currentFileName;
			set
			{
				_currentFileName = value;
				GetBindingExpression(Window.TitleProperty).UpdateTarget();
			}
		}

		private void OpenFileDialogGCode_FileOk(object sender, System.ComponentModel.CancelEventArgs e)
		{
			if (machine.Mode == Machine.OperatingMode.SendFile)
				return;

			CurrentFileName = "";
			ToolPath = GCodeFile.Empty;

			openFileDialogGCode.InitialDirectory = System.IO.Path.GetDirectoryName(openFileDialogGCode.FileName);

			try
			{
				machine.SetFile(System.IO.File.ReadAllLines(openFileDialogGCode.FileName));
				CurrentFileName = System.IO.Path.GetFileName(openFileDialogGCode.FileName);
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message);
			}

			HeightMapApplied = false;
		}

		private void SaveFileDialogGCode_FileOk(object sender, System.ComponentModel.CancelEventArgs e)
		{
			if (machine.Mode == Machine.OperatingMode.SendFile)
				return;

			try
			{
				ToolPath.Save(saveFileDialogGCode.FileName);
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message);
			}
		}

		private void ButtonOpen_Click(object sender, RoutedEventArgs e)
		{
			if (machine.Mode == Machine.OperatingMode.SendFile)
				return;

			// prevent exception when the drive letter doesn't exist
			if (!System.IO.Directory.Exists(openFileDialogGCode.InitialDirectory))
			{
				openFileDialogGCode.InitialDirectory = "";
			}
			openFileDialogGCode.ShowDialog();
		}

		private void ButtonSave_Click(object sender, RoutedEventArgs e)
		{
			if (machine.Mode == Machine.OperatingMode.SendFile)
				return;

			saveFileDialogGCode.ShowDialog();
		}

		private void ButtonClear_Click(object sender, RoutedEventArgs e)
		{
			if (machine.Mode == Machine.OperatingMode.SendFile)
				return;

			machine.ClearFile();
			CurrentFileName = "";
		}

		private async void ButtonFileStart_Click(object sender, RoutedEventArgs e)
		{
			// Optionally turn the spindle on and give it time to spin up before
			// motion starts. SendLine only works in Manual mode, which is the
			// mode the machine is in both before an initial start and after a pause.
			if (Properties.Settings.Default.SpindleControlOnPause
				&& machine.Connected
				&& machine.Mode == Machine.OperatingMode.Manual)
			{
				machine.SendLine("M3");

				double warmup = Properties.Settings.Default.SpindleWarmupSeconds;
				if (warmup > 0)
					await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(warmup));

				// the user (or another action) may have changed state while we waited
				if (machine.Mode != Machine.OperatingMode.Manual)
					return;
			}

			machine.FileStart();
		}

		private void ButtonFilePause_Click(object sender, RoutedEventArgs e)
		{
			// FilePause switches the machine back to Manual mode, so SendLine is
			// allowed afterwards and the spindle can be stopped while paused.
			machine.FilePause();

			if (Properties.Settings.Default.SpindleControlOnPause
				&& machine.Connected
				&& machine.Mode == Machine.OperatingMode.Manual)
			{
				machine.SendLine("M5");
			}
		}

		private void ButtonFileGoto_Click(object sender, RoutedEventArgs e)
		{
			if (machine.Mode == Machine.OperatingMode.SendFile)
				return;

			EnterNumberWindow enw = new EnterNumberWindow(machine.FilePosition + 1);
			enw.Title = "Enter new line number";
			enw.Owner = this;
			enw.User_Ok += Enw_User_Ok_Goto;
			enw.Show();
		}

		private void Enw_User_Ok_Goto(double value)
		{
			if (machine.Mode == Machine.OperatingMode.SendFile)
				return;

			machine.FileGoto((int)value - 1);
		}
	}
}
