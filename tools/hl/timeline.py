"""Print the milestone timeline of a match log (reports/*.jsonl)."""
import json, sys, collections
KEYS = ("clue_found","law_marked","wrong_mark","anchor_found","component_picked","component_delivered",
        "binding_started","binding_step","bound","escaped","downed","revived","echo","pacing","hidden_law_reveal","said_name","lured","ability")
def main(path):
    ev = [json.loads(l) for l in open(path)]
    for e in ev:
        if e["kind"] in KEYS:
            print(f"{e['s']:7.1f}s  {e['kind']:20s} {e['actor']:9s} {e['detail']}")
    print(collections.Counter(e["kind"] for e in ev).most_common(12))
if __name__ == "__main__":
    main(sys.argv[1])
