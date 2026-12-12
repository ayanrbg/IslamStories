using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace FairyTales.Lessons.Play
{
    // ─────────────────────────── a level of a simple game, as JSON (plan §2.16, stage 1) ───────────────────────────
    //
    // A level is a little world (props placed in world units: x, y — the point where the prop touches the table,
    // w — its width) seen through a camera that cuts between shots (wide / medium / close-up), and a list of steps.
    // Each step is one simple gesture: drag, tap, rub, shake, pour, swipe. A new level = a new JSON + art, no code.
    //
    // World units: the y axis points up, (0, 0) is the middle of the world; a shot of height h shows h units
    // from the bottom of the screen to the top (on a narrow iPad the camera backs off to keep minW in view).

    public class PlayLevel
    {
        public string id;
        /// <summary>Resources folders to look for sprites in, in order (e.g. "Games/dastarkhan/art").</summary>
        public List<string> art = new();
        /// <summary>The wall behind everything (fills the screen, does not move with the camera).</summary>
        public string backdrop = "#F3E4D2";
        /// <summary>Optional picture over the backdrop colour, scaled to cover the screen (a soft wall).</summary>
        public string backdropSprite;
        /// <summary>A soft light over the scene: warm glow from the window side, darker corners (depth, not a flat colour).</summary>
        public bool light = true;
        public string startShot;
        public Dictionary<string, PlayShot> shots = new();
        public List<PlayPropData> props = new();
        public List<PlayStepData> steps = new();
        /// <summary>The shot for the final celebration (the first shot if empty).</summary>
        public string endShot;

        // Islam inside the game (plan §2.15): the same words open and close every level, every day.
        /// <summary>The phrase that opens the level (a key of Resources/Play/phrases.json); "" — none.</summary>
        public string begin = "bismillah";
        /// <summary>The phrase that closes the level, after the celebration; "" — none.</summary>
        public string end = "alhamdulillah";
        /// <summary>The sticker the level gives for the album, with one fact said by the voice.</summary>
        public PlaySticker sticker;
    }

    public class PlaySticker
    {
        /// <summary>The album's key (one sticker per thing: dates, kumgan, quran…).</summary>
        public string id;
        public string sprite;
        /// <summary>What the voice says (a key of Resources/Play/prompts.json): just the thing's name, «Финики!» — no
        /// sentences for a child (user, 2026-12-11). The fact («dates are in the Quran») is for the parent's album.</summary>
        public string say;
    }

    public class PlayShot
    {
        public float x, y;
        /// <summary>World units from the bottom of the screen to the top.</summary>
        public float h = 1600f;
        /// <summary>World units that must stay visible across (narrow screens zoom out to keep them).</summary>
        public float minW;
        /// <summary>How the camera gets here: move (a dolly, default) | fade (a quick dip, for a new angle: from
        /// the side view to an overhead close-up, where a camera move would show the seam between the two).</summary>
        public string cut;
    }

    public class PlayPropData
    {
        public string id;
        public string sprite;
        /// <summary>The contact point: where the prop stands on the table (bottom centre of the picture).</summary>
        public float x, y;
        /// <summary>Width in world units; the height follows the picture.</summary>
        public float w = 300f;
        /// <summary>Never anything but 1: squashing a picture makes it look stretched (user, 2026-12-10) — a plate
        /// on a table is drawn at that angle, not squashed. Kept only so PlayLevelTests can refuse it.</summary>
        public float flat = 1f;
        /// <summary>back (moves slower: parallax) | main | front (moves faster, over everything).</summary>
        public string layer = "main";
        public bool shadow = true;
        /// <summary>A soft prop (dough, foam): its mesh dents and smears under the finger and wobbles back.</summary>
        public bool soft;
        /// <summary>Not on the stage at the start; a step shows it (pops in).</summary>
        public bool hidden;
        /// <summary>null | breathe (slow swell) | alive (a living tool: breathes and wiggles now and then) | float (a soap bubble: bobs and sways)
        /// | flow (running water: trembles fast and thin).</summary>
        public string idle;
        /// <summary>Other looks of the prop (name → sprite), cross-faded by steps (raw → golden).</summary>
        public Dictionary<string, string> states;
        /// <summary>A plain colour box instead of a picture (stand-ins for tables while there is no art).</summary>
        public string color;
        /// <summary>Height override for colour boxes (and pictures, if set).</summary>
        public float h;
        /// <summary>Particles that rise from the prop all the time while it is on the stage: steam, bubbles.</summary>
        public string ambient;
        /// <summary>Never squashed, wobbled or bounced: drawn people (grandma, grandpa). A jelly person looks creepy
        /// (user, 2026-12-10: no cut-out people animation); they only stand and receive.</summary>
        public bool still;
        /// <summary>Starting size (1 = w). Dough is drawn as big as the sheet it becomes and starts small, so rolling
        /// can grow it into the sheet instead of fading one outline through another.</summary>
        public float scale = 1f;
        /// <summary>Grows around its middle, not from its foot: things seen from above (dough on the table).</summary>
        public bool centred;
        /// <summary>Sits on another prop and goes wherever it goes (crumbs and foam on a plate that is carried to the sink).
        /// x, y are still world units at the start.</summary>
        public string on;
    }

    public class PlayStepData
    {
        /// <summary>drag | tap | rub | shake | pour | swipe | trace | scrub (a tool — soap, a towel — follows the finger, the
        /// <see cref="items"/> under it — mud, drops — fade away) | cook (no gesture: the child watches — things fry
        /// in the <see cref="tool"/> for <see cref="amount"/> seconds, then the <see cref="items"/> hop out onto the target)
        /// | faucet (tap the tap: it turns to <see cref="state"/>; if the water was off it runs — <see cref="tool"/> is the water,
        /// <see cref="from"/>/<see cref="to"/> the spout and where it lands — and washes the <see cref="items"/> off over
        /// <see cref="amount"/> seconds; if it was running, the tap closes and the water stops: water is not wasted).</summary>
        public string type;
        /// <summary>The camera cuts to this shot before the step.</summary>
        public string shot;
        /// <summary>drag: the props to bring to the target. shake: the props that change under the tool. scrub: the spots
        /// to clean. tap: things to pop, one tap each (bubbles). pour: things the water washes away (foam).</summary>
        public List<string> items;
        /// <summary>scrub: what each item turns into when it is clean (mud → foam), in the order of <see cref="items"/>.</summary>
        public List<string> become;
        public string target;
        /// <summary>shake / pour: the prop the child moves.</summary>
        public string tool;
        /// <summary>drag: on (lands on the target) | into (sinks into it: a pot, a bucket) | give (handed to a person:
        /// it flies to them and vanishes with sparkles; the person does not move).</summary>
        public string land = "on";
        /// <summary>drag: where each item lands, [dx, dy] from the target's contact point (auto if empty).</summary>
        public List<float[]> slots;
        /// <summary>drag: build a stack (a pyramid of dishes) — the items go one by one in the order of <see cref="items"/>
        /// onto their <see cref="slots"/>; a pale copy of the next one shows where it goes; another item goes back home
        /// and the right one hops.</summary>
        public bool stack;
        /// <summary>drag: the items stay in the target and go wherever it goes (fruit in a colander that is shaken next);
        /// a later drag takes them out again.</summary>
        public bool stick;
        /// <summary>scrub: the items are layers (mud painted exactly over the lamb) rubbed off where the tool goes,
        /// a hole under the brush at a time; the clean picture under them shows through.</summary>
        public bool erase;
        /// <summary>tap: taps to finish.</summary>
        public int count = 3;
        /// <summary>rub / shake: finger travel to finish (world units); pour: seconds of pouring.</summary>
        public float amount;
        /// <summary>shake: the items grow to this size (× w) as the step goes — dough under a rolling pin; 0 = no change.</summary>
        public float grow;
        /// <summary>The particles of the action: dust, sparkle, flour, splash, sugar, bubbles, steam, oil.</summary>
        public string fx;
        /// <summary>The state (a key of the target's / items' states) the action turns them into.</summary>
        public string state;
        /// <summary>Props that pop in when the step starts / puff away when it ends.</summary>
        public List<string> show, hideAfter;
        /// <summary>Props that pop in after the step (the result: a full plate).</summary>
        public List<string> showAfter;
        /// <summary>swipe: the line, [x, y] from the target's contact point.</summary>
        public float[] from, to;

        /// <summary>trace: the letter to trace (its picture is the target prop: sprite "Letters/ba").</summary>
        public string letter;
        /// <summary>The voice prompt of the step (a key of Resources/Play/prompts.json or Games/common/prompts.json),
        /// said when the step starts and again with every second hint.</summary>
        public string say;
        /// <summary>The phrase of the moment, after this step (plan §2.15): built something beautiful — mashallah,
        /// were treated — jazakallah. At most one per level besides the opening and closing ones.</summary>
        public string phrase;

        [JsonIgnore] public Vector2 From => from is { Length: 2 } ? new Vector2(from[0], from[1]) : Vector2.zero;
        [JsonIgnore] public Vector2 To => to is { Length: 2 } ? new Vector2(to[0], to[1]) : Vector2.zero;
    }
}
