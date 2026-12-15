"""Export measurement rows and test names from two Unity NUnit XML results."""
import argparse
import csv
from pathlib import Path
import xml.etree.ElementTree as ET


MEASURES = {
    "ROT": ("rotation", "index,t,euler_step_deg,slerp_step_deg,euler_total_deg,slerp_total_deg"),
    "EDGE": ("threshold", "attack,limit_m,offset_m,overlap"),
    "FRAME": ("windows", "attack,tick,elapsed_s,active,hits,boss_hp"),
    "DEFENSE": ("defense", "response,hits,hp,energy,ink,pose"),
}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("edit", type=Path)
    parser.add_argument("play", type=Path)
    parser.add_argument("out", type=Path)
    args = parser.parse_args()
    tables = {name: [columns.split(",")] for name, columns in MEASURES.values()}
    tables["tests"] = [["mode", "name", "result"]]
    for mode, source in (("EditMode", args.edit), ("PlayMode", args.play)):
        for test in ET.parse(source).iter("test-case"):
            fullname = test.attrib["fullname"]
            tables["tests"].append([mode, fullname, test.attrib["result"]])
            if not fullname.startswith("RealmOfInk.Combat.Tests.CombatMeasurements."):
                continue
            for line in test.findtext("output", "").splitlines():
                key, *row = line.strip().split(",")
                if key in MEASURES:
                    table = tables[MEASURES[key][0]]
                    if len(row) != len(table[0]):
                        raise ValueError(line)
                    table.append(row)
    args.out.mkdir(parents=True, exist_ok=True)
    for name, rows in tables.items():
        if len(rows) < 2:
            raise ValueError(f"No samples for {name}")
        with (args.out / f"{name}.csv").open("w", encoding="utf-8", newline="") as file:
            csv.writer(file, lineterminator="\n").writerows(rows)
        print(f"{name}: {len(rows) - 1}")


if __name__ == "__main__":
    main()
