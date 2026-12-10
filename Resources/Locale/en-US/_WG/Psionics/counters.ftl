# The noise grenade. Its player-facing name is not final: change it here only.
ent-WGPsionicNoiseGrenade = depth charge
    .desc = A charge that screams for twenty seconds when it goes off. It hurts nobody. Psions hate it.

# Damping restraints
ent-WGPsionicDampingCuffs = damping cuffs
    .desc = Handcuffs that hum. A psion wearing them cannot hold a thought still.
wg-psionics-refuse-restrained = The cuffs hum through your bones. You cannot hold a thought still.

# The white-noise generator
ent-WGPsionicWhiteNoiseGenerator = white-noise generator
    .desc = Fills the whole hull with a hiss nobody quite hears. No psion aboard can draw while it runs. It drinks power.

# Forced out of the Undertow
wg-psionics-forced-up = The scream drags you up into the world.

# The dulling drug
wg-reagent-name-hebetine = hebetine
wg-reagent-desc-hebetine = A grey sedative that dulls the mind's quiet. A psion on it can draw nothing new.
wg-psionics-dulled = Something grey settles over your thoughts. The quiet will not come.
wg-psionics-dulled-end = The grey lifts. The quiet can reach you again.
wg-reagent-effect-guidebook-psionic-dull =
    { $chance ->
        [1] Stops
        *[other] stop
    } a psion drawing any new Hold for { NATURALFIXED($time, 0) } seconds
