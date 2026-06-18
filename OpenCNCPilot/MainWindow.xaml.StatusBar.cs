using System;
using System.Windows;

namespace OpenCNCPilot
{
	partial class MainWindow
	{
		// GRBL real-time "Toggle Spindle Stop" override (valid only during a hold).
		private const byte GrblToggleSpindleStop = 0x9E;

		/// <summary>
		/// Issues a feed hold and, if spindle control is enabled, stops the spindle
		/// using GRBL's real-time Toggle Spindle Stop command. That command is only
		/// accepted once the machine has actually entered the Hold state, so we wait
		/// for the status to report "Hold" before sending it. The spindle is restored
		/// automatically by GRBL (with its built-in spin-up delay) on cycle start.
		/// </summary>
		private void FeedHoldWithSpindle()
		{
			machine.FeedHold();

			if (!Properties.Settings.Default.SpindleControlOnPause || !machine.Connected)
				return;

			// Already holding (e.g. pressed twice) – send immediately.
			if (machine.Status != null && machine.Status.StartsWith("Hold"))
			{
				machine.SendControl(GrblToggleSpindleStop);
				return;
			}

			// Only arm the deferred send while the machine is actually moving,
			// otherwise the handler could linger and fire on an unrelated later hold.
			if (machine.Status == null || !machine.Status.StartsWith("Run"))
				return;

			Action handler = null;
			handler = () =>
			{
				if (machine.Status != null && machine.Status.StartsWith("Hold"))
				{
					machine.SendControl(GrblToggleSpindleStop);
					machine.StatusChanged -= handler;
				}
				else if (machine.Status == null
					|| (!machine.Status.StartsWith("Run") && !machine.Status.StartsWith("Hold")))
				{
					// hold was cancelled / machine left the run state – give up.
					machine.StatusChanged -= handler;
				}
			};

			machine.StatusChanged += handler;
		}

		private void ButtonFeedHold_Click(object sender, RoutedEventArgs e)
		{
			FeedHoldWithSpindle();
		}

		private void ButtonCycleStart_Click(object sender, RoutedEventArgs e)
		{
			machine.CycleStart();
		}

		private void ButtonSoftReset_Click(object sender, RoutedEventArgs e)
		{
			machine.SoftReset();
		}
	}
}
