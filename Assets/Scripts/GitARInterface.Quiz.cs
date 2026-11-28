using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GitARInterface
{
    readonly GitLessonQuiz quiz = new GitLessonQuiz();
    Button finishLesson, quizNext, quizBack;
    readonly Button[] quizChoices = new Button[3];
    RectTransform quizShade, quizCard;
    TextMeshProUGUI quizProgress, quizPrompt, quizFeedback;
    bool quizPortrait;
    float quizWidth;
    static readonly Color Gold = new Color(1f, 0.80f, 0.28f);

    void BuildQuiz()
    {
        finishLesson = Action("Finish lesson & quiz", footer, Gold, OpenQuiz);
        quizShade = Card("Quiz overlay", safe, new Color(0.01f, 0.025f, 0.045f, 0.97f));
        quizShade.anchorMin = Vector2.zero; quizShade.anchorMax = Vector2.one;
        quizShade.offsetMin = quizShade.offsetMax = Vector2.zero;
        quizCard = Card("Quiz card", quizShade, Panel);
        quizCard.anchorMin = quizCard.anchorMax = new Vector2(0.5f, 0.5f);
        quizCard.pivot = new Vector2(0.5f, 0.5f);
        quizProgress = Text("Quiz progress", quizCard, 26, Gold, Vector2.zero, Vector2.zero);
        quizPrompt = Text("Quiz question", quizCard, 42, Ink, Vector2.zero, Vector2.zero);
        quizFeedback = Text("Quiz explanation", quizCard, 30, Muted, Vector2.zero, Vector2.zero);
        for (int i = 0; i < quizChoices.Length; i++)
        {
            int answer = i;
            quizChoices[i] = Action("Answer " + (char)('A' + i), quizCard, Ink, () => AnswerQuiz(answer));
            var colors = quizChoices[i].colors;
            colors.disabledColor = Color.white; // Keep the selected answer and explanation readable.
            quizChoices[i].colors = colors;
        }
        quizNext = Action("Next question", quizCard, Cyan, NextQuiz);
        quizBack = Action("Back to lesson", quizCard, Muted, () => { quizShade.gameObject.SetActive(false); app.Narration.Play("Lesson" + (lessonStep + 1)); });
        quizShade.gameObject.SetActive(false);
    }
    void LayoutQuiz(bool portrait, float panelWidth)
    {
        quizPortrait = portrait; quizWidth = panelWidth;
        finishLesson.transform.SetParent(portrait ? footer : header, false);
        if (portrait)
        {
            footer.sizeDelta = new Vector2(panelWidth, 780);
            PositionQuizButton(finishLesson, 24, 640, panelWidth - 48, 108, 34);
        }
        else PositionQuizButton(finishLesson, panelWidth - 310, 38, 286, 70, 19);
        float height = portrait ? 1240 : 760;
        quizCard.sizeDelta = new Vector2(panelWidth, height);
        float safeHeight = (portrait ? 1080f : 1400f) * Screen.safeArea.height / Screen.width;
        quizCard.localScale = Vector3.one * Mathf.Min(1, (safeHeight - 40) / height);
        SetTextLayout(quizProgress, portrait ? 28 : 18, 32, portrait ? 34 : 25, panelWidth - 64, 44);
        SetTextLayout(quizPrompt, portrait ? 42 : 29, 32, portrait ? 110 : 80, panelWidth - 64, portrait ? 180 : 100);
        for (int i = 0; i < quizChoices.Length; i++)
            PositionQuizButton(quizChoices[i], 32, (portrait ? 320 : 200) + i * (portrait ? 140 : 84), panelWidth - 64, portrait ? 120 : 72, portrait ? 33 : 22);
        SetTextLayout(quizFeedback, portrait ? 31 : 22, 32,
            quiz.Complete ? (portrait ? 400 : 260) : (portrait ? 780 : 470), panelWidth - 64,
            quiz.Complete ? (portrait ? 500 : 300) : (portrait ? 270 : 150));
        float buttonWidth = (panelWidth - 80) * 0.5f;
        PositionQuizButton(quizNext, 32, portrait ? 1090 : 650, buttonWidth, portrait ? 110 : 70, portrait ? 34 : 22);
        PositionQuizButton(quizBack, 48 + buttonWidth, portrait ? 1090 : 650, buttonWidth, portrait ? 110 : 70, portrait ? 32 : 22);
        LayoutNarrationControls(portrait, panelWidth);
        LayoutLesson(portrait, panelWidth);
    }
    static void PositionQuizButton(Button button, float x, float y, float width, float height, float font)
    {
        var rt = (RectTransform)button.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(width, height);
        button.GetComponentInChildren<TextMeshProUGUI>().fontSize = font;
    }
    void OpenQuiz()
    {
        if (!app.IsPlaced) return;
        quiz.Reset(); quizShade.gameObject.SetActive(true); RenderQuiz(); app.Narration.Play("Question1");
    }
    void AnswerQuiz(int choice)
    {
        if (!quiz.Answer(choice)) return;
        RenderQuiz(); app.Narration.Play("Answer" + (quiz.Index + 1));
    }
    void NextQuiz()
    {
        if (quiz.Complete) quiz.Reset(); else if (!quiz.Next()) return;
        RenderQuiz();
        app.Narration.Play(quiz.Complete ? "QuizComplete" : "Question" + (quiz.Index + 1));
    }
    void RenderQuiz()
    {
        LayoutQuiz(quizPortrait, quizWidth);
        foreach (var answer in quizChoices) answer.gameObject.SetActive(!quiz.Complete);
        quizNext.interactable = quiz.Complete || quiz.Answered;
        if (quiz.Complete)
        {
            quizProgress.text = "LESSON COMPLETE";
            quizPrompt.text = "Your score: " + quiz.Score + " / " + GitLessonQuiz.Questions.Length;
            quizFeedback.text = quiz.Score == GitLessonQuiz.Questions.Length
                ? "Great work! You have checked the key ideas: commits, branches, HEAD, merges and conflicts.\n\nReturn to the graph to explore more, or try the quiz again."
                : "Good practice! Review the explanations and try again whenever you like.\n\nYou can return to the graph to explore the ideas you want to practise.";
            QuizButtonText(quizNext, "Try again"); return;
        }
        quizProgress.text = "QUESTION " + (quiz.Index + 1) + " / " + GitLessonQuiz.Questions.Length + "     SCORE " + quiz.Score;
        quizPrompt.text = quiz.Current.Prompt;
        for (int i = 0; i < quizChoices.Length; i++)
        {
            QuizButtonText(quizChoices[i], (char)('A' + i) + ".  " + quiz.Current.Choices[i]);
            quizChoices[i].interactable = !quiz.Answered;
            quizChoices[i].GetComponent<Image>().color = quiz.Answered && i == quiz.Current.CorrectIndex
                ? new Color(0.035f, 0.30f, 0.25f)
                : quiz.Answered && i == quiz.SelectedAnswer ? new Color(0.34f, 0.075f, 0.10f) : new Color(0.065f, 0.11f, 0.16f);
        }
        quizFeedback.text = !quiz.Answered ? "Choose an answer to see the explanation."
            : (quiz.SelectedAnswer == quiz.Current.CorrectIndex ? "Correct!\n\n" : "Not quite. The answer is " + (char)('A' + quiz.Current.CorrectIndex) + ".\n\n") + quiz.Current.Explanation;
        QuizButtonText(quizNext, quiz.Index == GitLessonQuiz.Questions.Length - 1 ? "See results" : "Next question");
    }
    static void QuizButtonText(Button button, string label) { button.GetComponentInChildren<TextMeshProUGUI>().text = label; }
}
