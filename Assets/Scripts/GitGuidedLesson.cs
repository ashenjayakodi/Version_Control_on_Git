// Each page reconstructs its own state, so Back/Next never duplicates commits.
public static class GitGuidedLesson
{
    public static readonly string[] Titles = {
        "Start with a snapshot", "Save a commit", "Create a branch", "Work on your feature",
        "Switch back to main", "Work on main", "Bring the histories together",
        "Understand a conflict", "Resolve the conflict", "Ready for the quiz"
    };
    public static readonly string[] Explanations = {
        "Welcome. We will learn Git one step at a time. This first dot is the initial commit. The gold marker shows HEAD, your current position. Tap Next when you are ready.",
        "A commit saves a snapshot of your staged changes. We have added a second commit on main. Notice that HEAD moves with the branch to the newest commit.",
        "We have created a feature branch at the current commit. A branch is a pointer, so no new dot appears yet. We are now working on the feature branch.",
        "Now we save a commit on the feature branch. The purple dot shows its separate line of work. The main branch still points to the earlier commit.",
        "We have switched back to main. HEAD returns to the main branch. Switching branches changes your current position. It does not create a new commit.",
        "We have saved another commit on main. Both branches now contain new work. Follow the two paths from their shared starting point.",
        "We merge the feature branch into main. This lesson uses a merge commit with two parents. The connecting lines show how both histories come together.",
        "Here is a conflict example. Both branches changed the same setting differently. Git pauses the merge so we can choose the final content. Look at the two values below.",
        "We choose timeout equals sixty, stage the resolved file, and commit. The conflict marker disappears. The merge commit records our resolution and joins both histories.",
        "You have explored commits, branches, HEAD, merges, and conflicts. Use Back to review any step. When you are ready, tap Start quiz to check what you learned."
    };
    public static int Count => Titles.Length;
    public static void Apply(GitRepositoryModel repo, int step)
    {
        if (step < 0 || step >= Count) throw new System.ArgumentOutOfRangeException(nameof(step));
        repo.Reset();
        if (step >= 1) repo.CommitChanges();
        if (step >= 2) repo.SwitchBranch();
        if (step >= 3) repo.CommitChanges();
        if (step >= 4) repo.SwitchBranch();
        if (step >= 5) repo.CommitChanges();
        if (step >= 6) repo.MergeFeature();
        if (step >= 7) repo.ToggleConflict();
        if (step >= 8) repo.ToggleConflict();
    }
}
