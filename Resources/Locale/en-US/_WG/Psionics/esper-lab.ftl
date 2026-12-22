# The Esper lab: furniture, instruments, room kit and their messages.

ent-WGEsperThermalBench = reservoir bench
    .desc = An insulated calorimeter drum on a plinth, holding a reference mass at a known heat. The gauge on its front reads it.

ent-WGEsperHeatSink = heat cell
    .desc = A small insulated flask holding a reference mass. Its window shows how warm it is.

ent-WGEsperRelayPad = relay pad
    .desc = A ceramic puck that can be paired with one other. Use it in hand to send its twin a single pulse. Paired pads always show opposite spins.

ent-WGFieldCalibrationCoil = calibration coil
    .desc = An upright ring of brass windings on a post. Powered, it makes a small, steady magnetic field of known strength.

ent-WGEsperSuperpositionCradle = superposition cradle
    .desc = A smoked glass bell on a ceramic plinth, made in pairs. Seal one small thing in either and, as long as the room stays quiet, it is in both until someone looks.

ent-WGEsperLabTerminal = trace terminal
    .desc = A refurbished console with a new waveform display. It shows the lab's own instruments.

ent-WGEsperCalibrationPuck = calibration puck
    .desc = A loose test mass for Grip trials. Three light bars show where its rim sits.

ent-WGEsperLabStrip = strip light
    .desc = A soft light strip set into the foot of the wall above it. Place one tile south of a wall.

ent-WGMeditationChamber = isolation chamber
    .desc = A padded shell on spring mounts that closes around one person. Its lining keeps out the field's pull; docked to power, it keeps out the noise as well. Nothing gets out of it either.

ent-WGEsperMindScanner = neural scanning chair
    .desc = A worn clinic seat fitted with a ceramic halo. Sit, settle, and let it listen for a full session.

ent-WGEsperScanRecord = neural baseline record
    .desc = A sealed disk from a scanning chair. Feed it to a research server.

ent-WGEsperKineticBalance = kinetic balance
    .desc = A gyroscope hung between two ceramic points. It does nothing for hands. Grip it with something else and see what it does.

ent-WGEsperSurveyFork = noise survey fork
    .desc = A tuning fork with a meter in the grip. Strike it to read how loud the room is, and whether something is jamming the field in it. It reads the room, not the person holding it.

ent-WGEsperMantle = handler mantle
    .desc = A split coat for the Handlers who look after Espers in the lab. The channel in the clasp takes whatever colour you give it.

ent-WGEsperTempleBand = temple band
    .desc = A ceramic band with two soft contacts at the temples. It leaves the crown open. The contacts take whatever colour you give them.

ent-WGEsperLabWall = padded bulkhead
    .desc = A solid bulkhead faced with ceramic padding.

ent-WGEsperLabWallObservation = smoked panel wall
    .desc = A padded bulkhead with a dark, opaque observation panel.

ent-WGEsperLabWindow = observation window
    .desc = Smoked glass set flush into the padded wall face.

tiles-wg-esper-lab-ceramic = ceramic lab floor
tiles-wg-esper-lab-service = lab service grate
tiles-wg-esper-lab-sensitive = sensor lab floor
tiles-wg-esper-lab-threshold = lab threshold stripe

wg-esper-fork-reading = The fork rings out and settles. The room reads { $band }.
wg-esper-fork-reading-interference = The fork rings, then the note is dragged flat. Something is jamming the field here, set to { $level }. The room itself reads { $band }.
wg-esper-fork-last = Its meter last read { $band }.
wg-esper-fork-last-interference = Its needle is pinned by interference, set to { $level }. The room itself last read { $band }.
wg-esper-fork-unstruck = Strike it in your hand to read the room.
wg-esper-fork-silent = silent
wg-esper-fork-quiet = quiet
wg-esper-fork-murmur = murmuring
wg-esper-fork-loud = loud

wg-esper-chamber-refuse = The chamber's lining swallows it before it forms.
wg-esper-chamber-powered = Its dock light is lit. Closed, it shuts out the noise as well as the field.
wg-esper-chamber-unpowered = Its dock light is dark. Closed, it still keeps the field's pull off whoever is inside, but not the noise.

wg-esper-scanner-ready = Its halo is warm. A full session takes about a minute of stillness.
wg-esper-scanner-unpowered = Its halo is dark.
wg-esper-scanner-seated = The halo settles round your head and starts to listen.
wg-esper-scanner-interrupted = The halo loses you. The session starts again.
wg-esper-scanner-recent = Your last record is too recent to take again. Try in about { $minutes } { $minutes ->
        [one] minute
       *[other] minutes
    }.
wg-esper-scanner-done = The chair clicks and prints a record.

wg-esper-cradle-unpaired = It has no twin. Anchor another cradle nearby and both will find each other.
wg-esper-cradle-paired = Paired with a cradle { $tiles } { $tiles ->
        [one] tile
       *[other] tiles
    } away.
wg-esper-cradle-superposed = Its bell is full of a slow, undecided light.
wg-esper-cradle-tally = Found here { $here } { $here ->
        [one] time
       *[other] times
    }, in its twin { $there }.
wg-esper-cradle-observed = You look, and it is here.
wg-esper-cradle-decohered = The light in the bell collapses.
