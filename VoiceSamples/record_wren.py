"""Records every Wren line (voice: Heart) and writes wren.json, which the game reads for subtitles.
Edit LINES and run again. Pass ids to re-record only those. Needs make_samples.py's packages."""
import sys, os, json
from make_samples import *
DEST = os.path.join(OUT, "Voice")
# id, speed, subtitle[, spoken text if it differs]. "group_1", "group_2"... are variants of one reaction.
LINES = [
 ("intro_1", .97, "Okay, Ghost. I'm in your ear. Forty million people are walking around with Mordane's kill switch in their heads. Tomorrow, he sells it."),
 ("intro_2", .97, "You're no soldier. If they see you, you run. Let the building do the fighting."),
 ("intro_3", 1, "Side door, loading dock. Cheap lock. Aim at it and press 1.", "Side door, loading dock. Cheap lock. Aim at it, and press one."),
 ("floor2_1", 1, "Robotics. Those walkers don't blink, but their firmware's garbage. Reboot them and stroll on by."),
 ("floor2_2", 1, "You want the server core. It's behind lasers, so hit the monitoring room first and kill the grid."),
 ("floor3_1", .95, "This is it. The penthouse. Same loop every night: desk, monument, immersion chair, bar."),
 ("floor3_2", .98, "The security post runs the safety interlocks. Break those, and his own toys can kill him. Or get close, and do it by hand."),
 ("clear1", 1.02, "Nice. You're staff now. The lift lobby'll open for you."),
 ("lasers", 1.05, "Grid's dead. Server core. Go."),
 ("clear2", 1, "Executive access. Fancy. His private lift's in the south-east corner."),
 ("interlocks", .95, "Interlocks are gone. The chair takes any voltage you feed it, and that monument's hanging on one magnet. Now... wait for him."),
 ("down", .9, "Signal's flat. Silas Mordane is offline. Your ride's on the terrace. Come home."),
 ("spotted_1", 1.15, "They've seen you. Move! Break line of sight, now!"),
 ("spotted_2", 1.15, "You're made! Run, Ghost, run!"),
 ("spotted_3", 1.15, "Contact! Get a wall between you and them!"),
 ("spotted_4", 1.12, "That's an alarm. Don't fight it. Just go!"),
 ("lost_1", .92, "Okay... okay. They lost you. Breathe."),
 ("lost_2", .95, "They've got nothing. Stay low, they're still looking."),
 ("lost_3", .95, "Good. Now be very, very boring for a minute."),
 ("calm_1", .97, "All clear. They're back to their rounds."),
 ("calm_2", .95, "They gave up. Let's not do that again."),
 ("traced_1", 1.08, "They traced the breach! Someone's coming. Get out of there."),
 ("traced_2", 1.08, "Too slow, they felt that. Hide, then try again."),
 ("ram_1", 1, "You're almost out of RAM. Give it a second.", "You're almost out of ram. Give it a second."),
 ("ram_2", 1, "Deck's running dry. Pick your next one carefully."),
 ("hurt_1", 1.12, "You're hit bad. Get to cover!"),
 ("hurt_2", 1.12, "Your vitals are tanking. Hide, now!"),
 ("idle_1", .95, "Still with me, Ghost?"),
 ("idle_2", .95, "Take your time. It's only forty million people."),
 ("idle_3", .95, "I can see your heartbeat, so I know you're not dead. Keep moving."),
 ("dead_1", .88, "Ghost? Ghost... talk to me."),
 ("dead_2", .88, "No, no, no. Ghost, come in."),
]
if __name__ == "__main__":
    os.makedirs(DEST, exist_ok=True); want = set(sys.argv[1:]); pipe = KPipeline(lang_code="a", repo_id="hexgrad/Kokoro-82M"); meta = []
    for i, (key, speed, sub, *say) in enumerate(LINES):
        path = os.path.join(DEST, key + ".wav")
        if not want or key in want:
            a = level(trim(np.concatenate([np.asarray(r.audio) for r in pipe(say[0] if say else sub, voice="af_heart", speed=speed)])))
            y = level(radio(a, np.random.default_rng(i))); assert np.isfinite(y).all(); sf.write(path, y, SR, subtype="PCM_16")
        n = sf.info(path).duration; meta.append({"id": key, "text": sub}); print(f"{key:11s}{n:5.1f}s {len(sub)/n:4.1f} chars/s")
    json.dump({"lines": meta}, open(os.path.join(DEST, "wren.json"), "w", encoding="utf8"), indent=1)
