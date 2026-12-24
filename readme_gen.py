"""Numbers and defaults for README.src.md, read out of the code so the page cannot drift from the DLL (libs-Tools/readme-forge)."""
import os
import re

ROOT = os.path.dirname(os.path.abspath(__file__))

RUNE_SEALS = {
    "ᛒ": "what comes back", "ᛞ": "what is new", "ᚾ": "what to know first", "ᛊ": "the days that pass", "ᛉ": "what stays safe",
    "ᚠ": "the tools", "ᚨ": "the word that spreads", "ᛇ": "the steady pace", "ᚷ": "who runs what", "ᛗ": "the other mods",
    "ᛚ": "the settings", "ᛟ": "the thanks",
}

# What the page says of each setting. The names, defaults and ranges come from Plugin.cs; a setting missing on either side stops the forge.
WORDS = {
    "LockConfiguration": "The server's settings apply to everybody who has the mod, and only admins can change them.",
    "Enabled": "Master switch.",
    "ResetAfterDays": "In-game days from a place's last visit to its reset. The world clock stops while the server is empty.",
    "DaysPerPlace": "Kinds of place with their own number of days, as `name:days`, comma separated.",
    "SpreadPercent": "Each place's days are shifted by up to this many percent, always the same for the same place. 0 for no shift.",
    "QuietDistance": "A due place resets while every player is at least this far away (metres), and while the server is empty.",
    "TriggerDistance": "The last resort: a place still due resets when a player comes this close (metres).",
    "SafeDistance": "...but never while a player is this close to its edge, or inside its dungeon (metres).",
    "Include": "Outdoor locations that reset too, comma separated. Dungeons always do.",
    "SkipIfPlayerBuilt": "Leave a place alone while players have a base in it, and look again after another count.",
    "SmallBuildLimit": "Up to this many player-built pieces are not a base. A bed, ward, portal or chest always is.",
    "KeepDroppedItems": "Loot lying on the ground survives a reset.",
    "Exclude": "Locations that never reset, comma separated. Wins over `Include`.",
    "MsPerFrame": "Milliseconds of each frame Restless may use. Lower is gentler and slower.",
    "MinSecondsBetweenResets": "Seconds between two resets while players are online.",
    "Rumours": "Tell the next players near a refilled place that something is back.",
    "DungeonRumours": "The lines for places with an inside, separated by `\\|`.",
    "OutdoorRumours": "The lines for outdoor places, separated by `\\|`.",
    "VerboseLogging": "Log every first sight and visit, and for each reset what it kept and its longest steps.",
}
LONG = {"DungeonRumours", "OutdoorRumours"}


def _read(name):
    with open(os.path.join(ROOT, "Restless", name), encoding="utf-8") as f:
        return f.read()


def _rule(name):
    m = re.search(r"const (?:string|float) " + name + r"\s*=\s*(?:\"([^\"]*)\"|([0-9.]+)f)", _read("Rules.cs"))
    if not m:
        raise SystemExit(f"readme_gen: {name} not found in Rules.cs")
    return m.group(1) if m.group(1) is not None else m.group(2)


def _names(csv):
    return ", ".join(f"`{n.strip()}`" for n in csv.split(","))


def include(forge=None):
    return _names(_rule("DefaultInclude"))


def exclude(forge=None):
    return _names(_rule("DefaultExclude"))


def maxradius(forge=None):
    return _rule("MaxCommandRadius")


def settings(forge=None):
    code = _read("Plugin.cs")
    found = re.findall(r'= Bind\("([^"]+)", "(\w+)", ([^,]+),(.*?)\);', code, re.S)
    names = [f[1] for f in found]
    if len(names) != code.count("= Bind(") or set(names) != set(WORDS):
        raise SystemExit(f"readme_gen: the settings in Plugin.cs and WORDS differ: {sorted(set(names) ^ set(WORDS))}, {len(names)} read")
    out = ["| 🔒 Setting | Default | What it does |", "|---|---|---|"]
    for section in sorted({f[0] for f in found}):
        for sec, key, default, rest in found:
            if sec != section:
                continue
            default = default.strip()
            if default.startswith("Rules."):
                default = "" if key in LONG else _rule(default[6:])
            default = default.strip('"').removesuffix("f") if default != '""' else ""
            shown = f"`{default}`" if default else ("three lines" if key == "DungeonRumours" else "two lines" if key == "OutdoorRumours" else "empty")
            span = re.search(r"AcceptableValueRange<\w+>\(([0-9.]+)f?, ([0-9.]+)f?\)", rest)
            out.append(f"| `{key}` | {shown}{f' ({span.group(1)}-{span.group(2)})' if span else ''} | {WORDS[key]} |")
    return "\n".join(out)
