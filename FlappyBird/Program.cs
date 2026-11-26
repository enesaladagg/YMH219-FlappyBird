using FlappyBird.Engine;

namespace FlappyBird;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Composition Root: bağımlılıklar burada kurulup yukarıdan aşağı verilir.
        IScoreRepository scores = new ScoreRepository(ScoreRepository.DefaultPath);
        IProfileRepository profile = new ProfileRepository(ProfileRepository.DefaultPath);
        var engine = new GameEngine(scores, profile);

        Application.Run(new MainForm(engine));
    }
}
