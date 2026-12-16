using System;
using System.Drawing;
using System.Globalization;
using System.Resources;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OledShiftPlus
{
    public partial class Form1
    {
        private const string AutoStartRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartValueName = "OledShiftPlus";

        private readonly bool startMinimized;
        private bool minimizedOnStartupHandled;
        private bool exiting;
        private bool closePromptOpen;

        private ResourceManager resourceManager;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem trayShowItem;
        private ToolStripMenuItem trayAutoItem;
        private ToolStripMenuItem trayAutoStartItem;
        private ToolStripMenuItem trayExitItem;

        /// <summary>
        /// Restituisce la stringa localizzata per la chiave indicata, con fallback in inglese.
        /// </summary>
        private string GetText(string key, string englishDefault)
        {
            if (resourceManager == null)
            {
                return englishDefault;
            }

            try
            {
                return resourceManager.GetString(key, new CultureInfo("it-IT")) ?? englishDefault;
            }
            catch
            {
                return englishDefault;
            }
        }

        private void SetupTrayIcon()
        {
            if (trayIcon != null)
            {
                return;
            }

            trayShowItem = new ToolStripMenuItem(GetText("trayShow", "Show window"));
            trayShowItem.Font = new Font(trayShowItem.Font, FontStyle.Bold);
            trayShowItem.Click += (s, e) => ShowFromTray();

            trayAutoItem = new ToolStripMenuItem(GetText("trayAutomation", "Automation"));
            trayAutoItem.Click += TrayAutoItem_Click;

            trayAutoStartItem = new ToolStripMenuItem(GetText("trayAutoStart", "Start with Windows"));
            trayAutoStartItem.Click += TrayAutoStartItem_Click;

            trayExitItem = new ToolStripMenuItem(GetText("trayExit", "Exit"));
            trayExitItem.Click += TrayExitItem_Click;

            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add(trayShowItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(trayAutoItem);
            trayMenu.Items.Add(trayAutoStartItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(trayExitItem);
            trayMenu.Opening += TrayMenu_Opening;

            trayIcon = new NotifyIcon
            {
                Icon = this.Icon ?? SystemIcons.Application,
                Text = "OledShiftPlus",
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            trayIcon.DoubleClick += (s, e) => ShowFromTray();

            UpdateTrayState();
        }

        private void DisposeTrayIcon()
        {
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
                trayIcon = null;
            }

            if (trayMenu != null)
            {
                trayMenu.Dispose();
                trayMenu = null;
            }

            trayShowItem = null;
            trayAutoItem = null;
            trayAutoStartItem = null;
            trayExitItem = null;
        }

        private void UpdateTrayState()
        {
            if (trayAutoItem != null)
            {
                trayAutoItem.Checked = auto;
                trayAutoItem.Text = GetText("trayAutomation", "Automation") + (auto ? " [ON]" : " [OFF]");
            }

            if (trayAutoStartItem != null)
            {
                trayAutoStartItem.Checked = IsAutoStartEnabled();
            }
        }

        private void TrayMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            UpdateTrayState();
        }

        private void TrayAutoItem_Click(object sender, EventArgs e)
        {
            SetAutoMode(!auto);
        }

        private void TrayAutoStartItem_Click(object sender, EventArgs e)
        {
            bool enable = !IsAutoStartEnabled();
            if (!SetAutoStart(enable))
            {
                MessageBox.Show(
                    GetText("trayAutoStartError", "Unable to update the Windows startup setting."),
                    "OledShiftPlus",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            UpdateTrayState();
        }

        private void TrayExitItem_Click(object sender, EventArgs e)
        {
            exiting = true;
            Close();
        }

        /// <summary>
        /// Attiva o disattiva l'automazione e sincronizza pulsante e menu della tray.
        /// </summary>
        private void SetAutoMode(bool enabled)
        {
            auto = enabled;

            button2.Text = button2.Text
                .Replace("[ON]", enabled ? "[ON]" : "[OFF]")
                .Replace("[OFF]", enabled ? "[ON]" : "[OFF]");

            UpdateTrayState();
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegistryPath, false))
                {
                    return key?.GetValue(AutoStartValueName) is string value && !string.IsNullOrWhiteSpace(value);
                }
            }
            catch
            {
                return false;
            }
        }

        private bool SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegistryPath, true)
                    ?? Registry.CurrentUser.CreateSubKey(AutoStartRegistryPath, true))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    if (enable)
                    {
                        string exePath = Environment.ProcessPath;
                        if (string.IsNullOrEmpty(exePath))
                        {
                            exePath = Application.ExecutablePath;
                        }

                        key.SetValue(AutoStartValueName, $"\"{exePath}\" --minimized", RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(AutoStartValueName, false);
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized && Visible)
            {
                MinimizeToTray();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (startMinimized && !minimizedOnStartupHandled)
            {
                minimizedOnStartupHandled = true;
                // Eseguito dopo che il form è stato mostrato, così da non lasciare icone residue nella taskbar.
                BeginInvoke(new Action(MinimizeToTray));
            }
        }

        private void MinimizeToTray()
        {
            if (trayIcon == null)
            {
                return;
            }

            ShowInTaskbar = false;
            Hide();

            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            trayIcon.Visible = true;
            trayIcon.ShowBalloonTip(
                3000,
                "OledShiftPlus",
                GetText("trayMinimized", "OledShiftPlus is still running in the system tray."),
                ToolTipIcon.Info);
        }

        private void ShowFromTray()
        {
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            ShowInTaskbar = true;
            Show();

            if (WindowState != FormWindowState.Normal)
            {
                WindowState = FormWindowState.Normal;
            }

            Activate();
            BringToFront();
        }

        /// <summary>
        /// Mostra il modal di conferma alla chiusura del form.
        /// </summary>
        private void PromptCloseAction()
        {
            try
            {
                CloseAction action;
                using (CloseActionDialog dialog = new CloseActionDialog(
                    GetText("closeDialogTitle", "Close OledShiftPlus"),
                    GetText("closeDialogMessage", "Do you want to close OledShiftPlus completely or minimize it to the system tray?"),
                    GetText("closeDialogClose", "Close app"),
                    GetText("closeDialogMinimize", "Minimize to tray")))
                {
                    dialog.ShowDialog(this);
                    action = dialog.Action;
                }

                if (action == CloseAction.CloseApp)
                {
                    exiting = true;
                    Close();
                }
                else if (action == CloseAction.MinimizeToTray)
                {
                    MinimizeToTray();
                }
            }
            finally
            {
                closePromptOpen = false;
            }
        }
    }
}
