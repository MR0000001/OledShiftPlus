using System;
using System.Drawing;
using System.Windows.Forms;

namespace OledShiftPlus
{
    internal enum CloseAction
    {
        Cancel,
        CloseApp,
        MinimizeToTray
    }

    /// <summary>
    /// Modal mostrato quando l'utente tenta di chiudere la finestra principale.
    /// </summary>
    internal sealed class CloseActionDialog : Form
    {
        private readonly Button closeButton;
        private readonly Button minimizeButton;

        public CloseAction Action { get; private set; } = CloseAction.Cancel;

        public CloseActionDialog(string title, string message, string closeText, string minimizeText)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ShowIcon = false;
            MinimizeBox = false;
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.Black;
            ForeColor = Color.Crimson;
            ClientSize = new Size(430, 150);
            KeyPreview = true;

            Label messageLabel = new Label
            {
                Text = message,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.Crimson,
                BackColor = Color.Black,
                Margin = new Padding(8, 8, 8, 4)
            };

            closeButton = new Button
            {
                Text = closeText,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.Crimson,
                BackColor = Color.Black,
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 4, 4, 4),
                UseVisualStyleBackColor = false
            };
            closeButton.FlatAppearance.MouseOverBackColor = Color.Gold;
            closeButton.Click += (s, e) =>
            {
                Action = CloseAction.CloseApp;
                DialogResult = DialogResult.OK;
                Close();
            };

            minimizeButton = new Button
            {
                Text = minimizeText,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.Crimson,
                BackColor = Color.Black,
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 4, 4, 4),
                UseVisualStyleBackColor = false
            };
            minimizeButton.FlatAppearance.MouseOverBackColor = Color.Gold;
            minimizeButton.Click += (s, e) =>
            {
                Action = CloseAction.MinimizeToTray;
                DialogResult = DialogResult.OK;
                Close();
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Black,
                Padding = new Padding(8)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            layout.Controls.Add(messageLabel, 0, 0);
            layout.SetColumnSpan(messageLabel, 2);
            layout.Controls.Add(closeButton, 0, 1);
            layout.Controls.Add(minimizeButton, 1, 1);
            Controls.Add(layout);

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    Action = CloseAction.Cancel;
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            };
        }
    }
}
