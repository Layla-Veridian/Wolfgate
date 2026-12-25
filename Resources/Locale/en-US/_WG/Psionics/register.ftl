# The certificates Academy Arxum signs. They say how far an Esper can be trusted, never how strong they are.
wg-esper-certificate-none = No certificate
wg-esper-certificate-spark = Spark
wg-esper-certificate-spark-line = The bearer knows what they are, and can stop.
wg-esper-certificate-luminary = Luminary
wg-esper-certificate-luminary-line = The bearer can be trusted beside other people.
wg-esper-certificate-radiant = Radiant
wg-esper-certificate-radiant-line = The bearer can be sent out alone, and can teach.
wg-esper-certificate-astral = Astral
wg-esper-certificate-astral-line = You'd know.

# What the lab has to see before anybody signs.
wg-esper-proof-reading = A full reading in the chair
wg-esper-proof-stillness = Forty seconds of Stillness
wg-esper-proof-blindplate = The blind plate
wg-esper-proof-controlledcast = A controlled cast
wg-esper-proof-taught = Another Esper brought through
wg-esper-proof-pin = The pin

# The card.
ent-WGEsperCertificate = certificate of practice
    .desc = Issued by Academy Arxum to an Esper somebody was willing to sign for.
wg-esper-certificate-item = certificate of practice ({ $name })
wg-esper-certificate-examine = { $name }. { $certificate }.
wg-esper-certificate-examine-withdrawn = { $name }. The seal has been cut out.
wg-esper-certificate-signed = { $handler } signs for you. { $certificate }.
wg-esper-certificate-lost = Your certificate was withdrawn on { $day }. The trials are still there, and so are the Handlers.
wg-esper-certificate-withdrawn-by = { $day } · { $handler } · Envoy: { $envoy }
wg-esper-certificate-withdrawn-unknown = Not on the register

wg-esper-card-academy = ACADEMY ARXUM
wg-esper-card-practice = CERTIFICATE OF PRACTICE
wg-esper-card-motto =
    Be still.
    Hold on. Gently.
    Spend what you have.
wg-esper-card-bearer = THE BEARER
wg-esper-card-species = SPECIES
wg-esper-card-number = NUMBER
wg-esper-card-signed = SIGNED
wg-esper-card-seen = SEEN BY THE LAB
wg-esper-card-examiner = EXAMINER · LANTERN POST
wg-esper-card-unsigned = NOBODY SIGNS FOR THIS ONE
wg-esper-card-press = ARXUM · LP
wg-esper-card-withdrawn = WITHDRAWN
wg-esper-card-close = Close

# A card laid on Lab Control.
wg-esper-card-stands = The register agrees.
wg-esper-card-cut = The register doesn't agree. The desk cuts the seal out.

# The register, at Lab Control.
wg-esper-control-tab-register = Register
wg-esper-register-heading = 01 / ESPERS ON FILE
wg-esper-register-file-heading = 02 / FILE
wg-esper-register-search = Find a name
wg-esper-register-closed = You'll need ASF access to read this.
wg-esper-register-empty = Nobody yet. A full reading in the chair opens a file.
wg-esper-register-not-found = Nobody by that name.
wg-esper-register-more = { $count ->
    [one] One more. Search for a name.
   *[other] { $count } more. Search for a name.
}
wg-esper-register-aboard = Aboard
wg-esper-register-elsewhere = Elsewhere
wg-esper-register-pick = Pick a name.

wg-esper-register-mark-ready = Ready to sign
wg-esper-register-mark-asked = Waiting for the Envoy
wg-esper-register-mark-withdrawn = Withdrawn
wg-esper-register-mark-writtenup = Written up

wg-esper-register-unread = Never read by the lab
wg-esper-register-held = Signed by { $signer }, { $day }
wg-esper-register-held-astral = It comes with the pin
wg-esper-register-withdrawn = Withdrawn { $day }. { $handler } asked, { $envoy } agreed.
wg-esper-register-charged = A judge wrote them up for practising without a certificate.
wg-esper-register-asked = { $handler } wants it back: "{ $why }"

wg-esper-register-sign = Sign for { $certificate }
wg-esper-register-sign-nothing = Nothing to sign
wg-esper-register-print = Print their card
wg-esper-register-why = Why? The Envoy will read this.
wg-esper-register-ask = Ask for it back
wg-esper-register-ask-warning = The Envoy has to agree. Nothing changes until they do.
wg-esper-register-agree = Withdraw it
wg-esper-register-agree-warning = Their certificate goes, and so does everything the lab has seen but the reading. They'd have to sit every trial again.
wg-esper-register-refuse = Let them keep it
wg-esper-register-call-off = Never mind
wg-esper-register-strike = Strike it out
wg-esper-register-strike-warning = The register forgets that a judge ever wrote them up.

wg-esper-register-no-astral = Astral comes with the pin. There's nothing to sign.
wg-esper-register-no-astral-back = Only Arxum takes that one back.
wg-esper-register-no-proof = The lab hasn't seen enough yet.
wg-esper-register-no-more = They have everything the lab has seen them earn.
wg-esper-register-no-handler = Only a Handler signs.
wg-esper-register-no-handler-ask = Only a Handler can ask for it back.
wg-esper-register-no-own = Nobody signs for themselves.
wg-esper-register-no-blackout = They blacked out this shift. Next shift, then.
wg-esper-register-no-bearer = They'll have to be here, with their face showing.
wg-esper-register-no-card = They don't have a certificate.
wg-esper-register-no-request = Nobody has asked for it back.
wg-esper-register-no-envoy = That's for the Envoy to say.
wg-esper-register-no-charge = There's no charge to strike out.
wg-esper-register-no-handler-strike = Only a Handler strikes a charge out.
wg-esper-register-no-own-strike = Nobody strikes out their own.

# The console's log.
wg-esper-log-file-opened = { $name } · File { $number } opened.
wg-esper-log-file-noted = { $name } · On file: { $proof }
wg-esper-log-file-nameless = Reading finished. No name and no face, so no file.
wg-esper-log-signed = { $name } · { $certificate } · Signed by { $handler }
wg-esper-log-asked = { $name } · { $handler } asks for the certificate back.
wg-esper-log-withdrawn = { $name } · Certificate withdrawn. { $envoy } agreed.
wg-esper-log-kept = { $name } · Certificate kept. { $envoy } said no.
wg-esper-log-called-off = { $name } · { $handler } no longer wants the certificate back.
wg-esper-log-struck = { $name } · { $handler } struck a judge's charge out.
wg-esper-log-card-stands = { $name } · Card looked up. It stands.
wg-esper-log-card-cut = { $name } · Card looked up. Seal cut.

# What a judge's app and a doctor's scanner say. Nothing at all about an Esper who isn't on file.
wg-esper-standing-sanctioned = Sanctioned Esper. { $certificate }, signed by { $signer }.
wg-esper-standing-astral = Sanctioned Esper. { $certificate }.
wg-esper-standing-withdrawn = Unsanctioned Esper. Certificate withdrawn { $day }.
wg-esper-standing-charged = Written up for practising as an Esper without a certificate.
