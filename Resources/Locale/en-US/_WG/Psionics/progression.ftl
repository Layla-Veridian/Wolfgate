# The shrines, their trials and what comes of passing one.
ent-WGPsionicShrineRelic = humming relic
    .desc = A ring of black glass turning over a plinth nobody built. If you hold your breath, it hums.
ent-WGPsionicShrinePhantom = pale watcher
    .desc = Somebody is standing on the plinth. They are less there the harder you look.
wg-psionics-shrine-grid = Quiet place

wg-psionics-shrine-cold = It is cold, and it does nothing.
wg-psionics-shrine-nothing = It knows what you are. It has nothing for you yet.
wg-psionics-shrine-turned-away = It will not look at you. Not yet.
wg-psionics-shrine-examine-trial = [color=#6fb6ff]It has been waiting for you. Lay a hand on it.[/color]
wg-psionics-shrine-examine-choice = [color=#6fb6ff]There is a choice you have not made. It will hear it.[/color]
wg-psionics-shrine-examine-nothing = It knows what you are. It has nothing for you yet.

wg-psionics-relic-title = The relic
wg-psionics-relic-hint = Touch a cell and it turns, with every cell beside it. Make it silent.
wg-psionics-relic-touches = { $touches ->
        [one] { $touches } touch
       *[other] { $touches } touches
    }
wg-psionics-relic-silent = Silent.

wg-psionics-phantom-title = The watcher
wg-psionics-phantom-count = Question { $asked } of { $total }
wg-psionics-phantom-asks = [color=#8fb8d8][italic]{ $question }[/italic][/color]
wg-psionics-phantom-failed = [color=#8fb8d8][italic]It looks at you for a while. Then it is looking at something else, and you are not sure it ever saw you. Come back when you have been quiet for a time.[/italic][/color]
wg-psionics-phantom-leave = Leave

wg-psionics-choice-title = What you are
wg-psionics-choice-intro-primary = You are deep enough now to be one thing instead of nothing. What you take here is yours for good: it decides which powers come to you as you go deeper.
wg-psionics-choice-intro-secondary = There is room in you for a second discipline. It is yours for good, and it will never go as deep as your first.
wg-psionics-choice-about = [bold]{ $name }[/bold]
    { $description }
wg-psionics-choice-confirm-none = Choose a discipline
wg-psionics-choice-confirm = Take { $name }, for good
wg-psionics-chosen-primary = [color=#8fb8d8][italic]{ $discipline }. Now that it has a name, it was never going to be anything else.[/italic][/color]
wg-psionics-chosen-secondary = [color=#8fb8d8][italic]{ $discipline }, beside what you already were. It sits a little shallower, and it is yours.[/italic][/color]

wg-psionics-rank-up = [color=#8fb8d8][italic]Something that was shut in you is open. You can hold more of the quiet than you could.[/italic][/color] [color=#6fb6ff](Rank { $rank })[/color]
wg-psionics-rank-line-1 = Heard.
wg-psionics-rank-line-2 = Quieter.
wg-psionics-rank-line-3 = Two, now.
wg-psionics-rank-line-4 = Deeper.
wg-psionics-rank-line-5 = Nearly still.
wg-psionics-rank-line-6 = Silent.

# What a phantom may ask. The first answer to each is the right one.
wg-psionics-riddle-silence = What is broken the moment it is named?
wg-psionics-riddle-silence-1 = Silence
wg-psionics-riddle-silence-2 = A promise
wg-psionics-riddle-silence-3 = A mirror
wg-psionics-riddle-silence-4 = A fast

wg-psionics-riddle-echo = I answer in your own voice and have none of my own. What am I?
wg-psionics-riddle-echo-1 = An echo
wg-psionics-riddle-echo-2 = A liar
wg-psionics-riddle-echo-3 = A ghost
wg-psionics-riddle-echo-4 = A confession

wg-psionics-riddle-noise = The more of me there is round you, the less you can hold. What am I?
wg-psionics-riddle-noise-1 = Noise
wg-psionics-riddle-noise-2 = Fear
wg-psionics-riddle-noise-3 = Cold
wg-psionics-riddle-noise-4 = Company

wg-psionics-riddle-hold = What comes to you only when you stop?
wg-psionics-riddle-hold-1 = A Hold
wg-psionics-riddle-hold-2 = A wound
wg-psionics-riddle-hold-3 = An answer
wg-psionics-riddle-hold-4 = An enemy

wg-psionics-riddle-blood = What does the deep take from one who spends what they do not hold?
wg-psionics-riddle-blood-1 = Blood
wg-psionics-riddle-blood-2 = Sleep
wg-psionics-riddle-blood-3 = A name
wg-psionics-riddle-blood-4 = Nothing at all

wg-psionics-riddle-chrome = What can the field not pass through?
wg-psionics-riddle-chrome-1 = A body with machines running in it
wg-psionics-riddle-chrome-2 = A closed door
wg-psionics-riddle-chrome-3 = Deep water
wg-psionics-riddle-chrome-4 = The dark

wg-psionics-riddle-anchor = Where is the field strongest?
wg-psionics-riddle-anchor-1 = Where the world is anchored hardest
wg-psionics-riddle-anchor-2 = As far from anyone as you can get
wg-psionics-riddle-anchor-3 = Wherever the dead are
wg-psionics-riddle-anchor-4 = It is the same everywhere

wg-psionics-riddle-null = Something keeps count of every psion who is too loud. What is it called?
wg-psionics-riddle-null-1 = Null
wg-psionics-riddle-null-2 = The Lattice
wg-psionics-riddle-null-3 = Central
wg-psionics-riddle-null-4 = The Undertow

wg-psionics-riddle-halo = What do the ones who sleep in the void call the door they came through?
wg-psionics-riddle-halo-1 = The Black Halo
wg-psionics-riddle-halo-2 = The Lattice
wg-psionics-riddle-halo-3 = The Seam
wg-psionics-riddle-halo-4 = The Long Night

wg-psionics-riddle-breath = I weigh nothing, and nobody holds me for long. What am I?
wg-psionics-riddle-breath-1 = A breath
wg-psionics-riddle-breath-2 = A grudge
wg-psionics-riddle-breath-3 = A shadow
wg-psionics-riddle-breath-4 = A debt

wg-psionics-riddle-secret = If you have me, you want to share me. If you share me, you no longer have me. What am I?
wg-psionics-riddle-secret-1 = A secret
wg-psionics-riddle-secret-2 = A meal
wg-psionics-riddle-secret-3 = A fear
wg-psionics-riddle-secret-4 = A name

wg-psionics-riddle-debt = You have borrowed from the deep. What lights first, the next time you are still?
wg-psionics-riddle-debt-1 = Nothing, until what I borrowed is paid back
wg-psionics-riddle-debt-2 = A new edge, as it always does
wg-psionics-riddle-debt-3 = Every edge at once
wg-psionics-riddle-debt-4 = Whatever I ask for

wg-psionics-riddle-tomorrow = What is always coming and never here?
wg-psionics-riddle-tomorrow-1 = Tomorrow
wg-psionics-riddle-tomorrow-2 = The tide
wg-psionics-riddle-tomorrow-3 = Rescue
wg-psionics-riddle-tomorrow-4 = Sleep

wg-psionics-riddle-tell = When a psion spends what they hold, what does everyone near them notice?
wg-psionics-riddle-tell-1 = A moment with no sound in it
wg-psionics-riddle-tell-2 = A smell of burning
wg-psionics-riddle-tell-3 = A flash of light
wg-psionics-riddle-tell-4 = Nothing at all
