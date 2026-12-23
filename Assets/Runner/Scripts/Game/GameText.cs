using UnityEngine;

namespace Runner.Game
{
    /// <summary>Interface text in Portuguese or English, following the device language.</summary>
    public static class GameText
    {
        private static bool Portuguese => Application.systemLanguage == SystemLanguage.Portuguese;

        public static string Play => Portuguese ? "Jogar" : "Play";
        public static string PlayAgain => Portuguese ? "Jogar de novo" : "Play again";
        public static string Resume => Portuguese ? "Continuar" : "Resume";
        public static string Paused => Portuguese ? "Pausado" : "Paused";
        public static string Over => Portuguese ? "Fim de corrida" : "Run over";
        public static string NewBest => Portuguese ? "Novo recorde!" : "New best!";
        public static string Hint => Portuguese ? "Toque para pular. Segure para pular mais alto." : "Tap to jump. Hold to jump higher.";
        public static string SoundOn => Portuguese ? "Som: ligado" : "Sound: on";
        public static string SoundOff => Portuguese ? "Som: desligado" : "Sound: off";
        public static string Best(int score) => Portuguese ? $"Recorde: {score}" : $"Best: {score}";
        public static string Summary(int metres, int crystals) =>
            Portuguese ? $"{metres} m e {crystals} cristais" : $"{metres} m and {crystals} crystals";
    }
}
