namespace FlappyBird;

partial class MainForm
{
    /// <summary>Gerekli tasarımcı değişkeni.</summary>
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        gamePanel = new FlappyBird.UI.GamePanel();
        gameTimer = new System.Windows.Forms.Timer(components);
        SuspendLayout();
        //
        // gamePanel
        //
        gamePanel.Dock = DockStyle.Fill;
        gamePanel.Location = new Point(0, 0);
        gamePanel.Name = "gamePanel";
        gamePanel.Size = new Size(480, 720);
        gamePanel.TabIndex = 0;
        gamePanel.KeyDown += gamePanel_KeyDown;
        gamePanel.KeyUp += gamePanel_KeyUp;
        gamePanel.MouseDown += gamePanel_MouseDown;
        gamePanel.MouseMove += gamePanel_MouseMove;
        //
        // gameTimer
        //
        gameTimer.Interval = 10;
        gameTimer.Tick += gameTimer_Tick;
        //
        // MainForm
        //
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(480, 720);
        Controls.Add(gamePanel);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 - Flappy Bird";
        Deactivate += MainForm_Deactivate;
        FormClosed += MainForm_FormClosed;
        Load += MainForm_Load;
        Shown += MainForm_Shown;
        ResumeLayout(false);
    }

    #endregion

    private FlappyBird.UI.GamePanel gamePanel;
    private System.Windows.Forms.Timer gameTimer;
}
