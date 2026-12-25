"""Regenerate the shared CGS examples, or check them without writing."""
import argparse
import hashlib
import json
from pathlib import Path

OUTPUT = Path(__file__).with_name("shared-contract.json")
SINGLETONS = ["metadata", "layout", "characters"]


def compact(value):
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"))


def fingerprint(room, legacy=False):
    keys = set(SINGLETONS[:2])
    if not legacy and "characters" in room:
        keys.add("characters")
    for scene in json.loads(room["layout"]["value"]):
        keys.add("scene:" + scene["Id"])
        keys.update("block:" + block for block in scene["Blocks"])

    digest = hashlib.sha256()
    for key in sorted(keys, key=lambda k: k.encode("utf-16-be")):
        for part in (key, room[key]["value"]):
            units = len(part.encode("utf-16-le")) // 2
            digest.update(f"{units}:{part}".encode("utf-8"))
    return digest.hexdigest()


def vectors():
    meta = dict(Title="Prueba orbital", Authors="QA", Season=1, Episode="01", SceneNumberOffset=0)
    identity = dict(ProjectId="00000000-0000-4000-8000-000000000001",
                    Category="Episode", Season=1, Episode="01")
    scene = "00000000-0000-4000-8000-000000000003"
    heading = dict(Heading="INT. LAB - DIA", SourceHeading=None)
    block = dict(Id="00000000-0000-4000-8000-000000000004", Kind="Action",
                 CharacterId=None, Mode="Spoken", Parenthetical="", Text="La esfera gira.",
                 Cue="", SpeakerCue=None, ExportStyle="Action", SourceLines=None)
    person = dict(Id="pilot", Name="Lía", FullName="", VoiceT1="", SourceUrl="",
                  BibleProfile="", WorkingProfile="", Notes="", AccentColor="#BCA9DC",
                  ReferenceImageBase64=None, ProfileFields={}, Favorite=False)
    doc = dict(SchemaVersion=5, Id="00000000-0000-4000-8000-000000000002",
               Identity=identity, **meta, Characters=[person],
               Scenes=[dict(Id=scene, **heading, Blocks=[block])])
    base = {"metadata": compact(meta), "layout": compact([dict(Id=scene, Blocks=[block["Id"]])]),
            "scene:" + scene: compact(heading), "block:" + block["Id"]: compact(block)}
    cast = compact([person])

    def case(name, characters=cast, document=doc, extra=None, matches=True):
        values = base.copy()
        if characters is not None:
            values["characters"] = characters
        values.update(extra or {})
        room = {k: dict(value=v, revision=i) for i, (k, v) in enumerate(values.items(), 1)}
        return dict(name=name, document=document, room=room, fingerprint=fingerprint(room),
                    legacyFingerprint=fingerprint(room, legacy=True) if characters is not None else None,
                    matches=matches)

    yield case("local-cast-only", None)
    yield case("compact")
    yield case("indented-crlf", json.dumps([person], indent=2, ensure_ascii=False).replace("\n", "\r\n"))
    unicode_cast = [dict(person, Notes="🚀")]
    yield case("escaped-unicode-and-emoji", compact(unicode_cast).replace("í", r"\u00ed"),
               dict(doc, Characters=unicode_cast))
    yield case("reordered-fields", compact([dict(reversed(person.items()))]))
    yield case("omitted-defaults", compact([dict(Id=person["Id"], Name=person["Name"])]))
    deleted = dict(block, Id="00000000-0000-4000-8000-000000000005", Text="Borrado")
    yield case("inactive-block", extra={"block:" + deleted["Id"]: compact(deleted)})
    yield case("changed-profile", compact([dict(person, Notes="Cambio remoto")]), matches=False)
    changed = dict(doc["Scenes"][0], Blocks=[dict(block, Text="La esfera se detiene.")])
    yield case("changed-block", document=dict(doc, Scenes=[changed]), matches=False)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    data = dict(singletonKeys=SINGLETONS, vectors=list(vectors()))
    expected = json.dumps(data, indent=2, ensure_ascii=False) + "\n"
    if args.check:
        if not OUTPUT.exists() or OUTPUT.read_text(encoding="utf-8") != expected:
            parser.error(f"Regenerate {OUTPUT.name} with {Path(__file__).name}")
    else:
        OUTPUT.write_bytes(expected.encode("utf-8"))
