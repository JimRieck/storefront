# Prompts that shaped the work

I used Claude (Claude Code in a cloud workspace) as a pair programmer and reviewed every change before it was committed: first in chat, then as pull requests, and in the last steps on my own machine before pushing. These are the prompts that changed the direction of the work, lightly edited for length.

1. **Plan before code.** "Here is the take-home brief. Walk through it and make a roadmap. It's 3 to 4 hours, and they prefer a smaller, well-designed solution over a large one." This produced the roadmap: phases, an architecture sketch, a hand-traced outcome for every sample message, assumptions with product-owner questions, a test plan, and the Azure mapping.
2. **Phases.** "For the small 8 to 12 check-ins, what are the phases we'll build this in?"
3. **Pattern choice.** "What design pattern should we use? I'm thinking Domain Driven Design, so it's easy to change and to test. What were you thinking?" We settled on lightweight tactical DDD with a functional core and an imperative shell, plus Strategy for the rules.
4. **Aspire.** "What about using Aspire?" We kept it out of the base: it adds an AppHost project and orchestration that a single process with embedded SQLite doesn't need. It stays an optional last commit.
5. **Pairing mode.** I chose to pair commit by commit: "I'd like to review them before they are committed." After that, every step was a reviewed diff.
6. **Style corrections during review.** These were all applied and then written into `AGENTS.md` so later prompts followed them:
   - "Separate files for all of the records, not all in one file."
   - "The Json.cs file is weird to me." and "Even JsonDefaults doesn't seem like a great name." Serialization moved out of Core into a source-generated `IntakeJsonContext`.
   - "In the unit tests I'm seeing a lot of references to [1]. Is there a different way?" Tests now look items up by meaning.
   - "Remove the /// comments. If the parameters are named effectively, you don't need the comments."
   - "Parameters and method calls on multiple lines should be on one line."
   - "Where possible, use FluentAssertions."
   - "`Reasons.Count == 0` could use `.Any()`."
7. **Process.** "We should create feature branches for all of these changes and then have PRs for the code reviews." PRs #1 to #5 were reviewed on GitHub.
8. **Review comments on the publisher PR.**
   - "Call this one DecisionPublisher and leave the data type out of the name."
   - "Magic strings should go in a constants file."
   - "Is a do/while loop the only way to write this logic?"
   - Then: "Are there other magic strings or magic numbers that could be put into a meaningful constants file?"
