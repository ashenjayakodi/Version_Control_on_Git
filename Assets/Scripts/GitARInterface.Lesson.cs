using UnityEngine;
using UnityEngine.UI;

public sealed partial class GitARInterface
{
    int lessonStep;
    Button lessonBack, lessonNext;
    void BuildLessonControls()
    {
        foreach (var button in new[] { commit, switchBranch, merge, conflict, reset, finishLesson })
            button.gameObject.SetActive(false);
        lessonBack = Action("Back", footer, Muted, () => ChangeLessonStep(-1));
        lessonNext = Action("Next", footer, Cyan, () => ChangeLessonStep(1));
    }
    void ChangeLessonStep(int direction)
    {
        if (!app.IsPlaced) return;
        if (direction > 0 && lessonStep == GitGuidedLesson.Count - 1) { OpenQuiz(); return; }
        int next = Mathf.Clamp(lessonStep + direction, 0, GitGuidedLesson.Count - 1);
        if (next == lessonStep) return;
        lessonStep = next;
        app.ApplyLessonStep(lessonStep);
        app.Narration.Play("Lesson" + (lessonStep + 1));
    }
    void RefreshLesson()
    {
        eyebrow.text = "GIT / GUIDED LESSON     " + (lessonStep + 1) + " / " + GitGuidedLesson.Count;
        title.text = GitGuidedLesson.Titles[lessonStep];
        status.text = GitGuidedLesson.Explanations[lessonStep];
        lessonBack.interactable = app.IsPlaced && lessonStep > 0;
        lessonNext.interactable = app.IsPlaced;
        QuizButtonText(lessonNext, lessonStep == GitGuidedLesson.Count - 1 ? "Start quiz" : "Next");
    }
    void LayoutLesson(bool portrait, float width)
    {
        if (!lessonBack) return;
        footer.sizeDelta = new Vector2(width, portrait ? 700 : 460);
        SetTextLayout(status, portrait ? 32 : 22, 24, 22, width - 48, portrait ? 225 : 140);
        SetTextLayout(command, portrait ? 24 : 17, 24, portrait ? 262 : 174, width - 48, portrait ? 180 : 120);
        float half = (width - 60) / 2;
        PositionQuizButton(lessonBack, 24, portrait ? 460 : 310, half, portrait ? 108 : 60, portrait ? 36 : 23);
        PositionQuizButton(lessonNext, 36 + half, portrait ? 460 : 310, half, portrait ? 108 : 60, portrait ? 36 : 23);
        float third = (width - 72) / 3;
        voiceToggle.transform.SetParent(footer, false); voiceReplay.transform.SetParent(footer, false);
        PositionQuizButton(voiceToggle, 24, portrait ? 588 : 384, third, portrait ? 80 : 54, portrait ? 29 : 20);
        PositionQuizButton(voiceReplay, 36 + third, portrait ? 588 : 384, third, portrait ? 80 : 54, portrait ? 29 : 20);
        PositionQuizButton(move, 48 + third * 2, portrait ? 588 : 384, third, portrait ? 80 : 54, portrait ? 29 : 20);
    }
}
