using System.Collections.Generic;

// An in-memory lesson: these actions never execute real Git commands.
public sealed class GitRepositoryModel
{
    public sealed class Commit
    {
        public int Id;
        public bool Feature, Merge;
        public readonly List<Commit> Parents = new List<Commit>();
        public string Label => (Merge ? "M" : "C") + Id;
    }
    public readonly List<Commit> Commits = new List<Commit>();
    public Commit Main { get; private set; }
    public Commit Feature { get; private set; }
    public bool OnFeature { get; private set; }
    public bool Conflict { get; private set; }
    public Commit Head => OnFeature ? Feature : Main;
    public string Branch => OnFeature ? "feature/auth" : "main";
    public string Status { get; private set; }
    public string Command { get; private set; }
    public GitRepositoryModel() { Reset(); }
    public void Reset()
    {
        Commits.Clear(); Feature = null; OnFeature = Conflict = false;
        Main = Add(false, false);
        Say("Repository ready. Make a commit, then create a branch.", "$ git init\n$ git commit -m \"Initial commit\"");
    }
    Commit Add(bool feature, bool merge, params Commit[] parents)
    {
        var c = new Commit { Id = Commits.Count + 1, Feature = feature, Merge = merge };
        c.Parents.AddRange(parents); Commits.Add(c); return c;
    }
    public void CommitChanges()
    {
        if (Conflict) return;
        if (OnFeature) Feature = Add(true, false, Feature); else Main = Add(false, false, Main);
        Say("Saved " + Head.Label + " on " + Branch + ". HEAD follows this branch.",
            "$ git commit -m \"" + Head.Label + "\"\n> HEAD -> " + Branch);
    }
    public void SwitchBranch()
    {
        if (Conflict) return;
        if (Feature == null)
        {
            Feature = Main; OnFeature = true;
            Say("Branch created at " + Head.Label + ". Commit next to split the graph.",
                "$ git switch -c feature/auth\n> A branch is a pointer. No new commit is created.");
        }
        else
        {
            OnFeature = !OnFeature;
            Say("Switched to " + Branch + " at " + Head.Label + ".", "$ git switch " + Branch);
        }
    }
    public void MergeFeature()
    {
        if (Conflict) return;
        OnFeature = false;
        if (Feature == null)
        {
            Say("Create feature/auth first, then commit on it before merging.", "No feature branch exists yet."); return;
        }
        if (Contains(Main, Feature))
        {
            Say("Already up to date. Add a new feature commit before merging.", "$ git merge --no-ff feature/auth\n> Already up to date."); return;
        }
        Main = Add(false, true, Main, Feature);
        Say("Merged into main. The merge commit has two parents.",
            "$ git switch main\n$ git merge --no-ff feature/auth\n> Created " + Main.Label);
    }
    // A deliberately staged example: both branches edit the same line differently.
    public void ToggleConflict()
    {
        if (Conflict)
        {
            Conflict = false; Main = Add(false, true, Main, Feature);
            Say("Resolved with timeout = 60. The resolution is a merge commit.",
                "$ git add settings.txt\n$ git commit -m \"Resolve timeout conflict\""); return;
        }
        if (Feature == null) Feature = Main;
        Feature = Add(true, false, Feature); Main = Add(false, false, Main);
        OnFeature = false; Conflict = true;
        Say("Conflict lesson: both branches changed settings.txt. Tap Resolve to choose timeout = 60.",
            "$ git merge feature/auth\n<<<<<<< HEAD\ntimeout = 30\n=======\ntimeout = 60\n>>>>>>> feature/auth");
    }
    static bool Contains(Commit descendant, Commit ancestor)
    {
        var pending = new Stack<Commit>(); var visited = new HashSet<Commit>(); pending.Push(descendant);
        while (pending.Count > 0)
        {
            var c = pending.Pop(); if (c == ancestor) return true;
            if (!visited.Add(c)) continue;
            foreach (var p in c.Parents) pending.Push(p);
        }
        return false;
    }
    void Say(string status, string command) { Status = status; Command = command; }
}
