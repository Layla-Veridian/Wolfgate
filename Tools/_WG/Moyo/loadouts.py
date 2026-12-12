"""Offer the Moyo wardrobe wherever the Meridian clothing is offered.

Every loadout group under Resources/Prototypes/{Loadouts,_NF/Loadouts,_Mono/Loadouts} that carries a
WOLFGATE(MeridianClothing) block for a slot the Moyo wardrobe fills (jumpsuit, gloves, outer clothing, shoes, neck)
gets a WOLFGATE(Moyo) block with the matching pieces right after it. A group that already has the block gets the
pieces it lacks added to it, so the script can run again after an upstream merge adds groups or a new piece joins
the wardrobe. A group whose subgroup already carries
the pieces loses its own block again: the loadout window lists a group's own loadouts and then each subgroup's, so
the Pilot and Mercenary tabs would otherwise show every piece twice. Line endings are kept.

    python Tools/_WG/Moyo/loadouts.py          # write
    python Tools/_WG/Moyo/loadouts.py --check  # only list what would change
"""
import os
import re
import sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Resources",
                                     "Prototypes"))
DIRS = ["Loadouts", os.path.join("_NF", "Loadouts"), os.path.join("_Mono", "Loadouts")]
MERIDIAN_START = "# WOLFGATE(MeridianClothing) START"
# Blocks are found by the start of the marker, so ones written before the wardrobe opened to every species still count.
MOYO_MARK = "# WOLFGATE(Moyo) START: the Moyo wardrobe"
MOYO_START = MOYO_MARK + ", for every species"
END = "# WOLFGATE END"
# Meridian loadout id prefix -> the Moyo loadouts for the same slot.
SLOTS = {
    "Under": ["WGLoadoutMoyoAbyssSuit", "WGLoadoutMoyoColdSuit"],
    "Gloves": ["WGLoadoutMoyoAbyssGloves"],
    "Suit": ["WGLoadoutMoyoAbyssFormal", "WGLoadoutMoyoAbyssScoutArmour"],
    "Shoes": ["WGLoadoutMoyoAbyssThighhighs"],
    "Neck": ["WGLoadoutMoyoCoolingField"],
}


def loadout_files():
    files = []
    for d in DIRS:
        for dirpath, _, names in os.walk(os.path.join(ROOT, d)):
            files.extend(os.path.join(dirpath, n) for n in names if n.endswith(".yml"))
    return sorted(files)


def read(path):
    raw = open(path, "rb").read()
    return raw.decode("utf-8").replace("\r\n", "\n").split("\n"), b"\r\n" in raw


def write(path, lines, crlf):
    text = "\n".join(lines)
    if crlf:
        text = text.replace("\n", "\r\n")
    open(path, "wb").write(text.encode("utf-8"))


def documents(lines):
    """(start, end) of each top-level document; one starts at column 0 with "- type:"."""
    starts = [i for i, l in enumerate(lines) if l.startswith("- type:")] + [len(lines)]
    return list(zip(starts[:-1], starts[1:]))


def group_id(doc):
    return next((l.split(":", 1)[1].strip() for l in doc if l.startswith("  id:")), "?")


def rel(path):
    return os.path.relpath(path, ROOT).replace(os.sep, "/")


def subgroups_of(doc):
    ids = []
    for i, l in enumerate(doc):
        if l.strip() == "subgroups:":
            for s in doc[i + 1:]:
                # A commented-out subgroup does not end the list.
                if s.lstrip().startswith("#"):
                    continue
                m = re.match(r"\s*- (\S+)", s)
                if not m:
                    break
                ids.append(m.group(1))
    return ids


def scan():
    """Every loadout group: id -> (path, carries a Moyo block, subgroup ids)."""
    groups = {}
    for path in loadout_files():
        lines, _ = read(path)
        for a, b in documents(lines):
            doc = lines[a:b]
            if doc[0].strip() == "- type: loadoutGroup":
                groups[group_id(doc)] = (path, any(MOYO_MARK in l for l in doc), subgroups_of(doc))
    return groups


def meridian_items(doc):
    """The Moyo pieces a group's Meridian blocks call for, in wardrobe order."""
    prefixes = set()
    inside = False
    for line in doc:
        if line.strip().startswith(MERIDIAN_START):
            inside = True
        elif line.strip() == END:
            inside = False
        elif inside:
            m = re.match(r"\s*- WGMeridianLoadoutClothing([A-Z][a-z]+)", line)
            if m:
                prefixes.add(m.group(1))
    return [item for p in sorted(prefixes) if p in SLOTS for item in SLOTS[p]]


def extend(check):
    """Add the pieces a group's own Moyo wardrobe block lacks, at its end."""
    total = 0
    for path in loadout_files():
        lines, crlf = read(path)
        if not any(MOYO_MARK in l for l in lines):
            continue

        docs = documents(lines)
        out = lines[: docs[0][0]] if docs else lines[:]
        added = []
        for a, b in docs:
            doc = lines[a:b]
            if doc[0].strip() != "- type: loadoutGroup" or not any(MOYO_MARK in l for l in doc):
                out.extend(doc)
                continue

            listed = {l.strip()[2:] for l in doc if l.strip().startswith("- WGLoadoutMoyo")}
            missing = [item for item in meridian_items(doc) if item not in listed]
            inside = False
            for line in doc:
                if MOYO_MARK in line:
                    inside = True
                    indent = line[: len(line) - len(line.lstrip())]
                elif inside and line.strip() == END:
                    out.extend(f"{indent}- {item}" for item in missing)
                    inside = False
                    if missing:
                        added.append((group_id(doc), missing))
                out.append(line)

        if not added:
            continue
        total += len(added)
        for group, items in added:
            print(f"{rel(path)}: {group}: adds {', '.join(items)}")
        if not check:
            write(path, out, crlf)
    print(f"{total} groups {'would get' if check else 'got'} new pieces in their Moyo wardrobe")


def add(check):
    """Give every group with a Meridian block for a wardrobe slot the matching Moyo block, once."""
    groups = scan()
    total = 0
    for path in loadout_files():
        lines, crlf = read(path)
        if not any(MERIDIAN_START in l for l in lines):
            continue

        docs = documents(lines)
        out = lines[: docs[0][0]] if docs else lines[:]
        added = []
        for a, b in docs:
            doc = lines[a:b]
            # Not a group, has the block already, or a subgroup carries it (see dedupe): nothing to add.
            if doc[0].strip() != "- type: loadoutGroup" or any("WGLoadoutMoyo" in l for l in doc) or \
                    any(groups.get(s, ("", False, []))[1] for s in subgroups_of(doc)):
                out.extend(doc)
                continue

            done = False
            i = 0
            while i < len(doc):
                line = doc[i]
                out.append(line)
                if done or not line.strip().startswith(MERIDIAN_START):
                    i += 1
                    continue

                indent = line[: len(line) - len(line.lstrip())]
                prefixes = set()
                j = i + 1
                while j < len(doc) and doc[j].strip() != END:
                    m = re.match(r"\s*- WGMeridianLoadoutClothing([A-Z][a-z]+)", doc[j])
                    if m:
                        prefixes.add(m.group(1))
                    out.append(doc[j])
                    j += 1
                if j < len(doc):
                    out.append(doc[j])  # the Meridian END
                items = [item for p in sorted(prefixes) if p in SLOTS for item in SLOTS[p]]
                if items:
                    out.append(indent + MOYO_START)
                    out.extend(f"{indent}- {item}" for item in items)
                    out.append(indent + END)
                    added.append((group_id(doc), items))
                    done = True
                i = j + 1

        if not added:
            continue
        total += len(added)
        for group, items in added:
            print(f"{rel(path)}: {group}: {', '.join(items)}")
        if not check:
            write(path, out, crlf)
    print(f"{total} groups {'would get' if check else 'got'} the Moyo wardrobe")


def dedupe(check):
    """Strip the Moyo block from a group whose subgroup carries one: the window would list the pieces twice."""
    groups = scan()
    strip = {}
    for gid, (path, has, subgroups) in groups.items():
        if has and any(groups.get(s, ("", False, []))[1] for s in subgroups):
            strip.setdefault(path, []).append(gid)

    total = 0
    for path, ids in sorted(strip.items()):
        lines, crlf = read(path)
        out = []
        for a, b in [(0, documents(lines)[0][0])] + documents(lines):
            doc = lines[a:b]
            if doc and doc[0].strip() == "- type: loadoutGroup" and group_id(doc) in ids:
                i = 0
                while i < len(doc):
                    if MOYO_MARK in doc[i]:
                        j = i + 1
                        while j < len(doc) and doc[j].strip() != END:
                            j += 1
                        i = j + 1
                        continue
                    out.append(doc[i])
                    i += 1
                total += 1
                print(f"{rel(path)}: {group_id(doc)}: a subgroup carries the wardrobe, own block "
                      f"{'would be ' if check else ''}removed")
            else:
                out.extend(doc)
        if not check:
            write(path, out, crlf)
    print(f"{total} groups {'would lose' if check else 'lost'} a duplicate block")


def main():
    check = "--check" in sys.argv
    add(check)
    extend(check)
    dedupe(check)
    return 0


if __name__ == "__main__":
    sys.exit(main())
