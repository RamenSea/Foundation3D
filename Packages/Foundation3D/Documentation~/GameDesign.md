# Write game design

These rules are for an AI agent that writes the design of a game: a mechanic, a level or balance numbers.

- First read the designs and settings assets that the game already has. If you do not know the feeling that the game must give, ask the user.
- For a new game or a large mechanic, first give the user two or three ideas. They must differ in what the player does, not only in theme or numbers.
- If the open question is how something feels, offer to build a small playable version of each idea, so that the user can compare them in play.
  Do not build a large mechanic or a level before the user accepts its design.
- Docs/Design has the exact rules and start values, so that an agent can build them. If the game also has pages in Docs/Game, they
  describe the game as it is now, in ideas and not in values.
- Write one short file for each mechanic, in Docs/Design, with these parts:
  - Goal: what the player does, and the feeling that it must give, in two sentences.
  - Rules: a numbered list, with exact conditions, and numbers with units.
  - Edge cases: pause, death, restart, two inputs at once, and each mechanic that this one touches.
  - Values: the name of each value in the settings asset, its start value and its limits. After that, the asset is the source of truth.
  - Checks: one line for each rule that a test or a Play mode run can prove.
  - Not in this version: ideas that the user did not accept. Do not build them.
- For a level, first write "This level teaches X by making the player do Y". Do not add a part only to improve a number.
  After you build it, go through each exit, jump and door with simulated input, and only with the abilities that the player has there.
  If you cannot do one with input, list it as not checked.
- Mark your guesses about fun, feel and difficulty as guesses.
  After people play, change the design from their comments. Do not change it again and again from your own score.
  In a study (`LongRuns.md`), you can try many versions against a goal that you can measure. Give the user the best ones with their
  numbers. The user decides which one goes in the game.
- To balance numbers that depend on many matches, write simple bots that play them in plain C#, each match with its own PredictableRandom seed.
  Run them as a slow test, as "Tests" in `AGENTS.md` says.
  Give the user the win rates and the values that you suggest. Bots compare options. They do not show how people play.
- If the code and a design file differ, tell the user. Correct the one that the user says is wrong.
