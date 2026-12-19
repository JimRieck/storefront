# Key prompts

These are the prompts I (the candidate) gave the AI tools, in order. I used Claude in a project thread as a planning coordinator, with a Claude Code agent doing the work on my machine.

## Kick-off

> "Here are the instructions. Please review and create a roadmap and then we can get started."

I pasted the full brief and asked for a 3 to 4 hour plan split into commit-sized steps before any code was written. The roadmap is in [roadmap.md](roadmap.md).

> "Let's go and start on item #1, the scaffolding/projects"

## Steering during the build

Each step after that was approved with a short "push and step N". The coordinator turned each step into a detailed spec for the agent, listing the types, rules and specific test cases, often taken from `data/order-messages.json`. These are the prompts that changed how the work was done:

1. > "let's slow down a bit. instead of doing the local commit, make the step changes and then let me review and I'll tell you when to push."

   From then on, every step stayed uncommitted until I reviewed it.
2. > "ok we don't need the /// comments. Everything record/class/etc should be in its own file."
3. > "for the unit test I want you to use the fluent assertions library."
4. > "the format on the ship date should be mm/dd/yyyy"

   This led to a clarifying question. The decision was MM/dd/yyyy for display only, with ISO kept for machine formats, because OMS sends `2026-11-23`.
5. > "The MessagePartitioner class has a variable named b and another named hash. these names are not clear. make them more clear."
6. > "What is that class used for in the first place?"

   I asked the agent to justify the partitioner. The answer is summarized in DESIGN.md.
7. > "parameters on methods should be on the same line, not separate ones. scan the code base for this and make changes accordingly."

Each convention was added to [AGENTS.md](../../AGENTS.md) so later steps followed it without being reminded.

## Extra scope after the core service

8. > "We're not done because I want to add Asprire for ease of local development. I also want to add a Blazor UI with Mud Blazor."

   This became step 8 (the Aspire AppHost and ServiceDefaults) and step 9 (a Contracts project, `GET /stores` and `GET /decisions`, and the MudBlazor UI).
9. > "Do we have these 16 test cases completed?"

   I pasted the expected outcome of every message. The agent pointed to `IntakeReplayTests`, which asserts each one, and said where its coverage stops: the final load is checked, not the load after each message.
10. > "There's a bit of a styling issue with the calendar control for the ship date."

    I attached a screenshot of the ship date picker with the Fri and Sat columns cut off. The agent found the cause and fixed it (see [notes.md](notes.md)).
