cmd-wg_nullpanel-desc = Opens Null's panel: every psion, her voice, her switches and numbers.
cmd-wg_nullpanel-help = Usage: {$command}

wg-null-panel-title = Null
wg-null-panel-button = Null (Espers)
wg-null-panel-tab-psions = Psions
wg-null-panel-tab-voice = Her voice
wg-null-panel-tab-numbers = Switches and numbers

wg-null-panel-done = Done.
wg-null-panel-sent = Sent.
wg-null-panel-unknown = Null does not know that one.
wg-null-panel-gone = They are gone.
wg-null-panel-not-psion = They are not a psion.
wg-null-panel-no-offer = They cannot be asked: they are a psion already, or nobody is playing them.

# The list and the selected player
wg-null-panel-psions-only = Psions only
wg-null-panel-row-psion = { $name } · rank { $rank } · { $holds }/{ $capacity } · attention { $attention }
wg-null-panel-row-plain = { $name } · company { $company }
wg-null-panel-nobody = [color=#8fa3b8]Pick someone from the list.[/color]
wg-null-panel-none = None
wg-null-panel-yes = yes
wg-null-panel-no = no
wg-null-panel-detail-title = [bold]{ $name }[/bold] [color=#8fa3b8]({ $player })[/color]
wg-null-panel-detail = Rank { $rank }: { $primary } and { $secondary }.
    Holds [bold]{ $holds }[/bold] of { $capacity }, { $debt } borrowed. Field { $field }, { $quiet }. Ambient interference { $interference }/100.
    Attention [bold]{ $attention }[/bold], rung { $rung } of 6. Holds borrowed lately: { $blood }. Stilled for { $stilled } s more.
    Experience { $experience } of { $needed }. Trial waiting: { $trial }. Company { $company }.
    Powered implants: { $chrome }. Keystones: { $keystones }.
wg-null-panel-detail-plain = Not a psion. Company { $company }. Powered implants: { $chrome }. Null would make her offer: { $fits }.
wg-null-panel-quiet-silent = silent
wg-null-panel-quiet-quiet = quiet
wg-null-panel-quiet-murmur = a murmur
wg-null-panel-quiet-loud = loud
wg-null-panel-quiet-dampened = dampened

wg-null-panel-heading-psion = What they are
wg-null-panel-rank = Rank
wg-null-panel-rank-0 = 0: latent
wg-null-panel-rank-1 = 1: primary, depth 1
wg-null-panel-rank-2 = 2: primary, depth 2
wg-null-panel-rank-3 = 3: secondary, depth 1
wg-null-panel-rank-4 = 4: primary, depth 3
wg-null-panel-rank-5 = 5: secondary, depth 2
wg-null-panel-rank-6 = 6: primary, depth 4
wg-null-panel-set = Set
wg-null-panel-give = Give
wg-null-panel-grant = Grant
wg-null-panel-revoke = Revoke
wg-null-panel-remove = Unmake
wg-null-panel-offer = Offer latency
wg-null-panel-offer-tooltip = Asks them, in Null's voice, whether they want it. They may turn away.
wg-null-panel-primary = Primary
wg-null-panel-secondary = Secondary
wg-null-panel-holds = Holds
wg-null-panel-attention = Attention
wg-null-panel-experience = Experience
wg-null-panel-keystone = Keystone
wg-null-panel-bar = No Undercurrent
wg-null-panel-bar-tooltip = Takes the Undercurrent page away from this psion.

wg-null-panel-heading-answers = What Null does to them
wg-null-panel-words-placeholder = Her words for a whisper or under her eyes. Leave empty for one of her own.
wg-null-panel-headache = Headache
wg-null-panel-nosebleed = Nosebleed
wg-null-panel-whisper = Whisper
wg-null-panel-eyes = Her eyes
wg-null-panel-silence = Be silent
wg-null-panel-minutes = Minutes
wg-null-panel-still = The Stilling
wg-null-panel-release = Let them back in
wg-null-panel-look-through = The fleet looks through them
wg-null-panel-look-through-tooltip = A full hex at once and black eyes for a minute. When it ends they are stilled for twice the usual time.

# Her voice
wg-null-panel-heading-announce = An announcement
wg-null-panel-mode = Written
wg-null-panel-mode-words = In words
wg-null-panel-mode-code = In silence code
wg-null-panel-mode-sealed = Sealed
wg-null-panel-mode-words-hint = Everyone reads it.
wg-null-panel-mode-code-hint =
    Everyone sees the shapes. Psions are given the words beneath them.
    The code is a real one: each letter always has the same shape, so it can be learned.
wg-null-panel-mode-sealed-hint =
    Everyone sees shapes and nobody is given the words.
    The letters are scrambled, so it cannot be worked out. The shapes sent will not be these ones.
wg-null-panel-sender = From
wg-null-panel-title-placeholder = A title, or nothing
wg-null-panel-body-placeholder = What she says
wg-null-panel-preview = As a psion will see it
wg-null-panel-chip = Also show a notice at the top of the screen
wg-null-panel-announce = Speak
wg-null-panel-heading-presence = Her presence
wg-null-panel-presence-hint = Everyone in the game feels her for a moment: the sound drops away and the edges of the view cool. It does nothing else to anyone.
wg-null-panel-presence-doubt = A doubt
wg-null-panel-presence-hush = A hush
wg-null-panel-presence-weight = A weight
wg-null-panel-presence-placeholder = One line for everyone, or nothing
wg-null-panel-presence-send = Let them feel her
wg-null-panel-heading-scout = The fleet's scout
wg-null-panel-scout-hint =
    One vast shape on the sector map, seen only by psion eyes. The field is stronger near it.
    It keeps away from ADS patrols unless you hold it somewhere. These buttons act on the map you are on.
wg-null-panel-scout-nowhere = You are not on a map.
wg-null-panel-scout-none = There is no scout on this map.
wg-null-panel-scout-at = It is at { $x }, { $y }, { $distance } tiles from you, { $held ->
        [true] held where it was sent
       *[false] wandering
    }.
wg-null-panel-scout-summon = Bring it here
wg-null-panel-scout-release = Let it wander
wg-null-panel-scout-dismiss = Send it away

# Switches, Keystones and numbers
wg-null-panel-heading-switches = Switches
wg-null-panel-switch-enabled = Psionics works
wg-null-panel-switch-enabled-tooltip = Off, nobody draws and every power refuses.
wg-null-panel-switch-autonomy = Null answers by herself
wg-null-panel-switch-autonomy-tooltip = On, she climbs her ladder on loud psions without being told: headache, nosebleed, whisper, her eyes, the order, the Stilling. Off, she only does what this panel tells her.
wg-null-panel-switch-shipscale = Ship-scale powers
wg-null-panel-switch-shipscale-tooltip = On, Dead Ship and Gate are allowed. Off, every psion who has them gets Dead Calm and Recall instead, at once.
wg-null-panel-switch-undercurrent = The Undercurrent
wg-null-panel-switch-undercurrent-tooltip = Off, the roleplay page is taken from every psion.
wg-null-panel-switch-progression = Psions grow by themselves
wg-null-panel-switch-progression-tooltip = On, stillness, careful use and company earn experience. Off, only you give it.
wg-null-panel-switch-offers = Null makes her own offers
wg-null-panel-switch-offers-tooltip = On, she may offer latency to someone with no powered implants who has spent the round in company. Rarely, and they may turn away.
wg-null-panel-heading-keystones = Keystones
wg-null-panel-keystones-hint = A Keystone that is held back cannot be used by anyone who has it, until its moment.
wg-null-panel-keystone-allowed = { $keystone } may be used
wg-null-panel-heading-numbers = Numbers
wg-null-panel-standard = usually { $value }

wg-null-var-wg-psionics-draw-seconds = Seconds to draw one Hold in perfect quiet
wg-null-var-wg-psionics-draw-ceiling = Loudness at which drawing stops
wg-null-var-wg-psionics-draw-sunk = How much faster the draw is in perfect quiet (sunk, Stillwater)
wg-null-var-wg-psionics-slip-seconds = Seconds for noise to take one Hold, at its loudest
wg-null-var-wg-psionics-slip-floor = Loudness at which Holds start to slip
wg-null-var-wg-psionics-slip-dampened = Seconds for a dampener to take one Hold
wg-null-var-wg-psionics-overdraw-max = Holds that can be borrowed
wg-null-var-wg-psionics-overdraw-blackout = Seconds blacked out after the last borrowed Hold
wg-null-var-wg-psionics-overdraw-brain-chance = Chance that a borrowed cast hurts the brain, 0 to 1
wg-null-var-wg-psionics-overdraw-brain = Brain damage for each borrowed Hold, when it does
wg-null-var-wg-psionics-overdraw-stamina = Stamina lost for each borrowed Hold
wg-null-var-wg-psionics-field-band-falloff = Field lost for each Lattice band out from Central
wg-null-var-wg-psionics-field-anchor-floor = Share of the field left when every anchor is down
wg-null-var-wg-psionics-field-floor = The weakest the field can be anywhere
wg-null-var-wg-psionics-field-scout-bonus = Field added right beside the fleet's scout
wg-null-var-wg-psionics-field-scout-range = How far the scout's field reaches, on the sector map
wg-null-var-wg-psionics-defcon-noise = Noise everywhere for each DEFCON step below 5
wg-null-var-wg-psionics-chrome-factor = Share of a hostile power's time that works on powered implants
wg-null-var-wg-psionics-null-attention-decay = Attention a quiet psion loses each minute
wg-null-var-wg-psionics-null-attention-hold = Attention for each Hold spent
wg-null-var-wg-psionics-null-attention-debt = Attention for each Hold borrowed
wg-null-var-wg-psionics-null-stilling-minutes = Minutes the Stilling lasts
wg-null-var-wg-psionics-null-silence-seconds = Seconds of forced stillness when she orders silence
wg-null-var-wg-psionics-null-look-through-seconds = Seconds the fleet looks through someone
wg-null-var-wg-psionics-null-offer-company = Company someone needs before Null may make her offer
wg-null-var-wg-psionics-null-offer-chance = Chance each minute that she makes it to someone who fits
wg-null-var-wg-psionics-null-offer-limit = Offers she makes by herself in a round
wg-null-var-wg-psionics-rank-experience = Experience for the first rank (each later rank needs this much more)
wg-null-var-wg-psionics-experience-stillness-cap = Most experience a round of stillness gives
wg-null-var-wg-psionics-experience-use-cap = Most experience a round of careful use gives
wg-null-var-wg-psionics-experience-company-cap = Most experience a round of company gives
