// The end-of-lesson quiz is local: no accounts, timers, or network requests.
public sealed class GitLessonQuiz
{
    public sealed class Question
    {
        public readonly string Prompt, Explanation;
        public readonly string[] Choices;
        public readonly int CorrectIndex;
        public Question(string prompt, string[] choices, int correctIndex, string explanation)
        {
            Prompt = prompt; Choices = choices; CorrectIndex = correctIndex; Explanation = explanation;
        }
    }
    public static readonly Question[] Questions = {
        new Question("What does a Git commit save?", new[] {
            "A new copy of the Git application", "A snapshot of your staged changes", "Only the name of your branch"
        }, 1, "A commit records a snapshot of the changes you staged, together with a message and history information."),
        new Question("Does creating a branch also create a new commit?", new[] {
            "Yes, every branch creates two commits", "Yes, it always creates one commit", "No. The new branch points to an existing commit"
        }, 2, "A branch is a movable pointer. In the lesson, the graph splits only after you make a new commit on that branch."),
        new Question("What does HEAD identify in this lesson?", new[] {
            "The branch and commit currently checked out", "The oldest commit in every repository", "A file that stores all merge conflicts"
        }, 0, "HEAD shows your current position in the history. Normally it points to the checked-out branch, which points to a commit."),
        new Question("How many parents does the merge commit in this two-branch lesson have?", new[] {
            "One parent", "Two parents", "No parents"
        }, 1, "The lesson uses git merge --no-ff. Its merge commit joins the previous main tip and the feature tip, so it has two parents."),
        new Question("How do you finish resolving a merge conflict?", new[] {
            "Delete the whole repository", "Ignore the conflict markers and keep working", "Edit the conflict, stage the resolved file, then commit"
        }, 2, "Choose the final file content, remove conflict markers, run git add on the resolved file, then create the resolution commit.")
    };
    public int Index { get; private set; }
    public int Score { get; private set; }
    public int SelectedAnswer { get; private set; } = -1;
    public bool Complete { get; private set; }
    public bool Answered => SelectedAnswer >= 0;
    public Question Current => Questions[Index];
    public void Reset() { Index = Score = 0; SelectedAnswer = -1; Complete = false; }
    public bool Answer(int choice)
    {
        if (Complete || Answered || choice < 0 || choice >= Current.Choices.Length) return false;
        SelectedAnswer = choice;
        if (choice == Current.CorrectIndex) Score++;
        return true;
    }
    public bool Next()
    {
        if (Complete || !Answered) return false;
        if (Index == Questions.Length - 1) Complete = true;
        else { Index++; SelectedAnswer = -1; }
        return true;
    }
}
