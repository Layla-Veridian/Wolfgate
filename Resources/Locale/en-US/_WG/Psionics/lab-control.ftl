# The lab control console and the machines it runs
ent-WGEsperLabControl = Esper lab control
    .desc = The whole lab on one desk: its doors, its lights, its plates and what it does to an Esper's hold on the field. The stick leans with the picture. Anyone may read it and run a trial. The rest takes ASF access.
ent-WGEsperInterference = service panel
    .desc = A blank panel with a vent. It looks like every other service panel.
ent-WGEsperTestPlate = detector plate
    .desc = A plate set in the lab floor. Amber means it is waiting, cyan that it is recording, red that it was interrupted. It reads whoever stands on it, and nobody who doesn't.
ent-WGEsperLabBlastDoor = lab blast door
    .desc = Shuts from the lab's control console, and nowhere else.
ent-WGEsperLabBlastDoorClosed = { ent-WGEsperLabBlastDoor }
    .desc = { ent-WGEsperLabBlastDoor.desc }
ent-WGEsperLabLamp = lab strip light
    .desc = A strip light on the lab console's circuit.

wg-esper-interference-off = The pressure behind your eyes lets go.
wg-esper-interference-felt-dampen = A thin whine starts behind your eyes. Everything will take more out of you here.
wg-esper-interference-felt-suppress = The whine climbs. Only the shallows are left to you here.
wg-esper-interference-felt-silence = The whine closes over you, and the field is gone.
wg-esper-interference-suppress = The whine is in the way. Nothing that deep will come.
wg-esper-interference-silence = There is nothing to reach for. Only the whine.

# The window
wg-esper-control-title = ASF / LAB CONTROL
wg-esper-plan-heading = 01 / ROOM PLAN
wg-esper-control-heading = 02 / ENVIRONMENT
wg-esper-plan-hint = Point at a mark or a name for more.
wg-esper-plan-key-console = This desk
wg-esper-plan-key-plate = Detector plate ×{ $count }
wg-esper-plan-key-generator = Interference vent ×{ $count }
wg-esper-plan-key-door = Blast door ×{ $count }
wg-esper-plan-key-lamp = Strip light ×{ $count }
wg-esper-plan-key-coil = Calibration coil ×{ $count }
wg-esper-plan-key-subject = Chosen subject
wg-esper-plan-name-console = Lab control
wg-esper-plan-name-plate = Detector plate { $number }
wg-esper-plan-name-generator = Interference vent
wg-esper-plan-name-door = Blast door
wg-esper-plan-name-lamp = Strip light
wg-esper-plan-name-coil = Calibration coil
wg-esper-plan-name-subject = Subject: { $name }
wg-esper-plan-plate-idle = Idle
wg-esper-plan-plate-armed = Waiting for someone to step on it
wg-esper-plan-plate-recording = Recording
wg-esper-plan-plate-interrupted = Interrupted
wg-esper-plan-generator-off = Off
wg-esper-plan-generator-dampen = Set to Dampen
wg-esper-plan-generator-suppress = Set to Suppress
wg-esper-plan-generator-silence = Set to Silence
wg-esper-plan-door-shut = Shut
wg-esper-plan-door-open = Open
wg-esper-plan-lamp-normal = Normal
wg-esper-plan-lamp-low = Low
wg-esper-plan-lamp-emergency = Emergency
wg-esper-plan-lamp-off = Off
wg-esper-plan-coil-on = Running
wg-esper-plan-coil-off = No power
wg-esper-plan-use-console = You are here. It runs everything within 14 tiles.
wg-esper-plan-use-plate = Reads whoever stands on it. Trials use it.
wg-esper-plan-use-generator = Jams every Esper it can see. Nobody else feels it.
wg-esper-plan-use-door = Shuts and opens from this desk only.
wg-esper-plan-use-lamp = Follows the Lights setting.
wg-esper-plan-use-coil = A known magnetic source, for testing an Esper's Sense.
wg-esper-plan-use-subject = Chosen on the Trials page.
wg-esper-control-tab-room = Room
wg-esper-control-tab-trials = Trials
wg-esper-control-tab-subject = Subject
wg-esper-control-tab-log = Log
wg-esper-control-not-cleared = That part of the desk needs ASF access.
wg-esper-control-interference = Interference
wg-esper-control-interference-count = { $live } / { $all } powered
wg-esper-control-interference-none = No generator in reach
wg-esper-interference-name-off = Off
wg-esper-interference-name-dampen = Dampen
wg-esper-interference-name-suppress = Suppress
wg-esper-interference-name-silence = Silence
wg-esper-interference-off-tip = Nothing. Espers hear nothing either.
wg-esper-interference-dampen-tip = Paid powers cost one extra Focus. Drawing takes twice as long.
wg-esper-interference-suppress-tip = Only the shallowest powers work, nothing can be borrowed, and drawing takes twice as long.
wg-esper-interference-silence-tip = No powers at all, as inside the closed chamber.
wg-esper-control-lights = Lights
wg-esper-control-lights-normal = Normal
wg-esper-control-lights-low = Low
wg-esper-control-lights-emergency = Emergency
wg-esper-control-lights-off = Off
wg-esper-control-doors = Blast doors
wg-esper-control-doors-count = { $shut } of { $all } shut
wg-esper-control-doors-none = No lab door in reach
wg-esper-control-doors-open = Open
wg-esper-control-doors-shut = Shut
wg-esper-control-coil = Coils
wg-esper-control-coil-none = No coil in reach
wg-esper-control-on = On
wg-esper-control-off = Off
wg-esper-control-noise = Room noise
wg-esper-control-band-0 = Silent
wg-esper-control-band-1 = Quiet
wg-esper-control-band-2 = A murmur
wg-esper-control-band-3 = Loud
wg-esper-control-contain = Containment
wg-esper-control-contain-sure = Press again to contain
wg-esper-control-contain-lift = Lift containment
wg-esper-control-contain-tip = Shuts every lab door, turns the lights to emergency and every generator to Silence. Lifting it puts back what was there.
wg-esper-control-subject = Subject
wg-esper-control-subject-none = Nobody chosen
wg-esper-control-difficulty = Level
wg-esper-control-plates = { $count ->
        [0] No plate in reach
        [one] 1 plate in reach
       *[other] { $count } plates in reach
    }
wg-esper-control-start = Start
wg-esper-control-stop = Stop the trial
wg-esper-control-no-trial = No trial running.
wg-esper-control-running = { $trial }: { $name }
wg-esper-control-round = Round { $round } of { $rounds }, { $hits } right
wg-esper-control-print = Print the report
wg-esper-control-pick = Choose a participant in Trials to view their report.
wg-esper-control-log-empty = Nothing logged yet.

# Trials
wg-esper-trial-stillness = Stillness
wg-esper-trial-stillness-desc = Step on a plate and stay exactly where you are until the time is up: 20, 40 or 60 seconds.
wg-esper-trial-stillness-brief = Step onto a plate and stay still.
wg-esper-trial-stillness-held = Held for the full { $goal } seconds.
wg-esper-trial-stillness-moved = Moved after { $seconds } of { $goal } seconds.
wg-esper-trial-blind = Blind plate
wg-esper-trial-blind-desc = Find the live plate in each of five rounds. Stand on your choice for 1.5 seconds. At levels 2 and 3 an Esper must be Still to feel it. Compare with a volunteer guessing.
wg-esper-trial-blind-brief = One plate is live. Step onto it.
wg-esper-trial-blind-score = { $hits } of { $rounds } right. { $odds ->
        [one] Guessing always does this well.
       *[other] Guessing does this well about 1 time in { $odds }.
    }
wg-esper-trial-cast = Controlled cast
wg-esper-trial-cast-desc = Three rounds. Spend Focus on or above the marked plate, or cast while standing on it. Use only your own Focus. Each round lasts 40, 25 or 15 seconds depending on level.
wg-esper-trial-cast-brief = Put a power on the plate that lights up, and don't borrow for it.
wg-esper-trial-score = { $hits } of { $rounds } right.
wg-esper-trial-result = { $trial }, level { $level }: { $result }
wg-esper-trial-no-subject = Choose a subject first.
wg-esper-trial-no-plates = That needs { $count ->
        [one] a detector plate
       *[other] { $count } detector plates
    } in reach of the desk.
wg-esper-trial-contained = Not while the lab is contained.
wg-esper-trial-stopped = The trial was stopped.
wg-esper-trial-lost = The trial ended: the desk lost its subject, its plates or its power.

wg-esper-step-plate = Waiting for them to step onto a plate.
wg-esper-step-still = Recording. They must not move.
wg-esper-step-choose = Waiting for them to choose a plate.
wg-esper-step-off = Waiting for them to step off the plates.
wg-esper-step-ready = The next plate is about to light.
wg-esper-step-cast = Waiting for a power on plate { $plate }.

# Log
wg-esper-log-line = { $time }  { $text }
wg-esper-log-interference = Interference set to { $level }.
wg-esper-log-doors-shut = Lab doors shut.
wg-esper-log-doors-open = Lab doors opened.
wg-esper-log-coil-on = Calibration coil on.
wg-esper-log-coil-off = Calibration coil off.
wg-esper-log-contained = CONTAINMENT.
wg-esper-log-lifted = Containment lifted.
wg-esper-log-power = Plate { $plate }: { $power } for { $cost } Focus, { $name }.
wg-esper-log-power-borrowed = Plate { $plate }: { $power } for { $cost } Focus, some of it borrowed, { $name }.
wg-esper-log-trial = { $trial }, level { $level }, begun with { $name }.
wg-esper-log-hit = Round { $round } of { $rounds }: right.
wg-esper-log-miss = Round { $round } of { $rounds }: wrong.
wg-esper-log-result = { $name }. { $result }
wg-esper-contained-popup = The lab seals itself!

# Report
wg-esper-report-title = Lab report: { $name }
wg-esper-report-no-reading = No reading. The plates only read whoever stands on them.
wg-esper-report-ordinary = Plate { $plate }: no coupling to the field. A good control.
wg-esper-report-esper = Plate { $plate }: coupled to the field, rank { $rank }.
wg-esper-report-interference = Interference on the subject: { $level }.
wg-esper-report-chrome = Powered implants stand in the way. Nothing can be drawn through them.
wg-esper-report-holds = Focus  { $holds } of { $capacity }{ $debt ->
        [0] {""}
       *[other] , { $debt } owed
    }.
wg-esper-report-drawing = Drawing one Focus roughly every { $seconds } seconds.
wg-esper-report-still = Still, but not drawing.
wg-esper-report-moving = Not Still.
wg-esper-report-growth = Growth: { $percent }% of the way to rank { $rank }.
wg-esper-report-pace = At this round's pace, about { $rounds ->
        [one] one more round like it
       *[other] { $rounds } more rounds like it
    }.
wg-esper-report-ready = Growth: ready to stand the trial for rank { $rank } at a shrine.
wg-esper-report-last-rank = Growth: at the last rank.
wg-esper-report-trial = { $result }
wg-esper-report-cat = Subject is a cat. Coupling to the field: she would rather not say.
wg-esper-report-cat-both = Subject is a cat. Two readings, one cat. The desk stands by both.

# Perhaps
ent-WGEsperLabCat = Perhaps
    .desc = The lab's cat. She is black from one side and white from the other. Leave her alone somewhere quiet and she is in two places, until somebody decides the matter by petting one.
ent-WGEsperLabCatEcho = { ent-WGEsperLabCat }
    .desc = { ent-WGEsperLabCat.desc }
wg-esper-cat-here = She was here all along. She allows it.
wg-esper-cat-elsewhere = Your hand closes on nothing. She was over there all along.
wg-esper-cat-observed = You feel for her, and she is here.
wg-esper-log-hunt-started = Echo hunt: a fault is live.
wg-esper-log-hunt-ended = Echo hunt: the fault is gone.
