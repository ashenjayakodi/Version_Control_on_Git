using UnityEngine;
using UnityEngine.UI;

public sealed partial class GitARInterface
{
    Button voiceToggle, voiceReplay, quizVoiceToggle, quizVoiceReplay;
    void BuildNarrationControls()
    {
        voiceToggle = Action("Voice: on", footer, Cyan, ToggleVoice);
        voiceReplay = Action("Replay voice", footer, Muted, ReplayVoice);
        quizVoiceToggle = Action("Voice: on", quizCard, Cyan, ToggleVoice);
        quizVoiceReplay = Action("Replay", quizCard, Muted, ReplayVoice);
    }
    void ToggleVoice() { if (app.Narration) app.Narration.ToggleMute(); RefreshNarrationControls(); }
    void ReplayVoice() { if (app.Narration) app.Narration.Replay(); }
    void LayoutNarrationControls(bool portrait, float panelWidth)
    {
        if (!voiceToggle) return;
        voiceToggle.transform.SetParent(portrait ? footer : header, false);
        voiceReplay.transform.SetParent(portrait ? footer : header, false);
        if (portrait)
        {
            float width = (panelWidth - 72) / 3;
            PositionQuizButton(finishLesson, 24, 640, width, 108, 29);
            PositionQuizButton(voiceToggle, 36 + width, 640, width, 108, 32);
            PositionQuizButton(voiceReplay, 48 + width * 2, 640, width, 108, 32);
        }
        else
        {
            PositionQuizButton(voiceToggle, panelWidth - 364, 144, 164, 54, 19);
            PositionQuizButton(voiceReplay, panelWidth - 188, 144, 164, 54, 19);
        }
        PositionQuizButton(quizVoiceToggle, panelWidth - (portrait ? 380 : 348), portrait ? 22 : 18, portrait ? 172 : 156, portrait ? 60 : 48, portrait ? 26 : 18);
        PositionQuizButton(quizVoiceReplay, panelWidth - (portrait ? 196 : 180), portrait ? 22 : 18, portrait ? 172 : 156, portrait ? 60 : 48, portrait ? 26 : 18);
    }
    void RefreshNarrationControls()
    {
        if (!voiceToggle || !app.Narration) return;
        string label = app.Narration.Muted ? "Voice: off" : "Voice: on";
        QuizButtonText(voiceToggle, label); QuizButtonText(quizVoiceToggle, label);
        voiceReplay.interactable = quizVoiceReplay.interactable = app.Narration.CanReplay;
    }
}
