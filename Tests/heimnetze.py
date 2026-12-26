#!/usr/bin/env python3
"""Spielt Partien zwischen nachgebauten Heimnetzen: jeder Rechner und jeder Router ist ein eigener Netz-Namensraum mit echten iptables-Regeln.
Braucht root, iproute2, iptables und für die Freigabe miniupnpd. Vorher: dotnet build -c Release Tests
Aufruf: heimnetze.py [FALL …]; ohne Angabe alle. Je Fall ein Ordner mit den Meldungen aller Beteiligten in Tests/out/heimnetze."""
import os, re, shutil, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); DLL = HERE + "/bin/Release/net8.0/Tests.dll"; OUT = HERE + "/out/heimnetze"
STUN = "81.9.9.1:3478,81.9.9.2:3478"; BROKER = "81.9.9.9:47812"

# Name: (Router des Gastgebers, Router der Gäste, Einstellungen, erwartete Lage, erwarteter Ausgang)
# Router: normal = gewöhnlich, wechselt = anderer Anschluss für jede Gegenstelle, upnp / pmp = gibt frei, hand = von Hand weitergeleitet, doppelt = hinter dem Netz des Anbieters,
# offen = lässt Unbekanntes bis zu sich selbst, ohneudp = nur TCP. haus = Gast sitzt im selben Haus.
CASES = {
    "gewoehnlich": ("normal", ["normal"], "rueck", "Asking", "direkt mit Antwort"),
    "drei": ("normal", ["normal", "normal"], "", "Asking", "direkt mit Antwort"),
    "upnp": ("upnp", ["normal"], "", "Open", "direkt"),
    "natpmp": ("pmp", ["normal"], "", "Open", "direkt"),
    "vonhand": ("hand", ["normal"], "", "Asking", "direkt"),
    "upnpwechsel": ("upnp", ["wechselt"], "", "Open", "direkt"),
    "anbieter": ("doppelt", ["normal"], "", "Asking", "direkt mit Antwort"),
    "haus": ("normal", ["haus"], "", "Asking", "direkt"),
    "gastoffen": ("normal", ["offen"], "", "Asking", "direkt mit Antwort"),
    "offen": ("offen", ["normal"], "", "Asking", "kein Weg"),
    "gastfrei": ("wechselt", ["upnp"], "", "Fickle", "direkt mit Antwort"),
    "vermittelt2": ("wechselt", ["pmp"], "vermittler", "Broker", "direkt"),
    "verlust": ("normal", ["normal"], "verlust", "Asking", "direkt mit Antwort"),
    "gastwechsel": ("normal", ["wechselt"], "", "Asking", "kein Weg"),
    "vermittelt": ("normal", ["normal"], "vermittler rueck", "Broker", "direkt"),
    "vermittler": ("wechselt", ["wechselt"], "vermittler rueck", "Broker", "über Vermittler"),
    "wirtwechsel": ("wechselt", ["normal"], "", "Fickle", "kein Weg"),
    "firma": ("normal", ["ohneudp"], "vermittler", "Broker", "über Vermittler"),
    "firmenwirt": ("ohneudp", ["normal"], "vermittler", "Broker", "über Vermittler"),
}

def sh(cmd): subprocess.run(cmd, shell=True, check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)

class Net:
    def __init__(s, name, no): s.p = f"gm{no}"; s.no = no; s.spaces = []; s.dir = f"{OUT}/{name}"; s.procs = []; s.n = 0
    def space(s, name): ns = f"{s.p}{name}"; sh(f"ip netns add {ns}; ip -n {ns} link set lo up"); s.spaces.append(ns); return ns
    def cable(s, a, an, b, bn): s.n += 1; x, y = f"{s.p}x{s.n}", f"{s.p}y{s.n}"; sh(f"ip link add {x} type veth peer name {y}; ip link set {x} netns {a} name {an}; ip link set {y} netns {b} name {bn}; ip -n {a} link set {an} up; ip -n {b} link set {bn} up")
    def world(s):
        w = s.w = s.space("w"); sh(f"ip -n {w} link add br0 type bridge; ip -n {w} link set br0 up; ip -n {w} addr add 81.2.3.1/24 dev br0; ip netns exec {w} sysctl -qw net.ipv4.ip_forward=1")
        for i in (1, 2, 9): sh(f"ip -n {w} addr add 81.9.9.{i}/32 dev lo")
    def router(s, name, kind, wan, loss):
        """Router mit Heimnetz 192.168.1.0/24; seine Außenseite steckt an der Welt oder am Netz des Anbieters."""
        r = s.space("r" + name); up = s.w; bridge = "br0"
        if kind == "doppelt":
            c = s.space("c" + name); s.cable(c, "wan", s.w, "w" + name); sh(f"ip -n {s.w} link set w{name} master br0; ip -n {c} addr add {wan}/24 dev wan; ip -n {c} route add default via 81.2.3.1; ip -n {c} link add br0 type bridge; ip -n {c} link set br0 up; ip -n {c} addr add 100.64.0.1/24 dev br0"); s.rules(c, "br0", "normal", 0); up = c; wan = "100.64.0.10"
        s.cable(r, "wan", up, "w" + name); sh(f"ip -n {up} link set w{name} master {bridge}; ip -n {r} addr add {wan}/24 dev wan; ip -n {r} route add default via {'100.64.0.1' if kind == 'doppelt' else '81.2.3.1'}; ip -n {r} link add lan type bridge; ip -n {r} link set lan up; ip -n {r} addr add 192.168.1.1/24 dev lan"); s.rules(r, "lan", kind, loss)
        if kind in ("upnp", "pmp", "doppelt"):
            conf = f"{s.dir}/miniupnpd-{name}.conf"; chains = "table inet mu {\n chain forward { type filter hook forward priority 0; policy accept; jump mf; }\n chain mf { }\n chain pre { type nat hook prerouting priority -100; policy accept; jump mp; }\n chain mp { }\n chain post { type nat hook postrouting priority 100; policy accept; jump mo; }\n chain mo { }\n}\n"
            subprocess.run(["ip", "netns", "exec", r, "nft", "-f", "-"], input=chains.encode(), check=True)
            open(conf, "w").write(f"ext_ifname=wan\nlistening_ip=lan\nport=0\nenable_upnp={'no' if kind == 'pmp' else 'yes'}\nenable_pcp_pmp={'no' if kind == 'upnp' else 'yes'}\nsecure_mode=yes\nuuid=51bd1467-58b8-441d-a104-dc9a2910b2a{s.no % 10}\nupnp_table_name=mu\nupnp_nat_table_name=mu\nupnp_forward_chain=mf\nupnp_nat_chain=mp\nupnp_nat_postrouting_chain=mo\nlease_file={s.dir}/freigaben-{name}\nallow 1024-65535 0.0.0.0/0 1024-65535\n")
            s.start(r, f"router-{name}", ["miniupnpd", "-d", "-f", conf, "-P", f"{s.dir}/miniupnpd-{name}.pid"])
        return r
    def rules(s, r, lan, kind, loss):
        t = f"ip netns exec {r} iptables"; sh(f"ip netns exec {r} sysctl -qw net.ipv4.ip_forward=1")
        if loss: sh(f"{t} -A FORWARD -p udp -m statistic --mode random --probability {loss} -j DROP")
        if kind == "ohneudp": sh(f"{t} -A FORWARD -p udp -j DROP")
        sh(f"{t} -P FORWARD DROP; {t} -A FORWARD -i {lan} -j ACCEPT; {t} -A FORWARD -m conntrack --ctstate ESTABLISHED,RELATED,DNAT -j ACCEPT; {t} -t nat -A POSTROUTING -o wan -j MASQUERADE{' --random-fully' if kind == 'wechselt' else ''}")
        if kind != "offen": sh(f"{t} -P INPUT DROP; {t} -A INPUT -i {lan} -j ACCEPT; {t} -A INPUT -m conntrack --ctstate ESTABLISHED,RELATED -j ACCEPT")
        if kind == "hand": sh(f"{t} -t nat -A PREROUTING -i wan -p udp --dport 47811 -j DNAT --to-destination 192.168.1.10")
    def machine(s, name, router, ip): m = s.space(name); s.cable(m, "eth0", router, "l" + name); sh(f"ip -n {router} link set l{name} master lan; ip -n {m} addr add {ip}/24 dev eth0; ip -n {m} route add default via 192.168.1.1"); return m
    def start(s, ns, log, cmd): p = subprocess.Popen(["ip", "netns", "exec", ns] + cmd, stdout=open(f"{s.dir}/{log}.txt", "w"), stderr=subprocess.STDOUT, env={**os.environ, "GRENZMARK_STUN": STUN, "DOTNET_TieredPGO": "0"}); s.procs.append(p); return p
    def end(s, ns, log, *args): return s.start(ns, log, ["dotnet", DLL, "gegenstelle", *args])
    def close(s):
        for p in s.procs: p.terminate()
        for p in s.procs:
            try: p.wait(5)
            except subprocess.TimeoutExpired: p.kill()
        for ns in s.spaces: subprocess.run(["ip", "netns", "del", ns], stderr=subprocess.DEVNULL)

def play(name, no):
    host, guests, extra, reach, goal = CASES[name]; n = Net(name, no); shutil.rmtree(n.dir, ignore_errors=True); os.makedirs(n.dir); begun = time.time(); loss = .03 if "verlust" in extra else 0
    try:
        n.world(); n.end(n.w, "spiegel", "spiegel", *STUN.split(","))
        if "vermittler" in extra.split(): n.end(n.w, "vermittler", "vermittler", "47812")
        r = n.router("a", host, "81.2.3.10", loss); a = n.machine("a", r, "192.168.1.10"); time.sleep(1.5); h = n.end(a, "gastgeber", "gastgeber", n.dir, str(len(guests)), *([BROKER] if "vermittler" in extra.split() else [])); gs = []
        for i, kind in enumerate(guests):
            g = "b" if i == 0 else "d"; q = r if kind == "haus" else n.router(g, kind, f"81.2.3.{20 + i}", loss); gs.append(n.end(n.machine(g, q, f"192.168.1.{20 + i}"), f"gast{i + 1}", "gast", n.dir, ("Anna", "Bo")[i], *(["rueck"] if "rueck" in extra else [])))
        for g in gs: g.wait(130)
        if goal != "kein Weg": h.wait(60)
        logs = {f[:-4]: open(f"{n.dir}/{f}").read() for f in os.listdir(n.dir) if f.startswith("gast") and f.endswith(".txt")}; bad = []
        if f"Lage {reach}" not in logs["gastgeber"]: bad.append(f"Lage nicht {reach}")
        guest = [v for k, v in logs.items() if k != "gastgeber"]
        for t in guest:
            if goal == "kein Weg": bad += [] if "kein Weg" in t else ["fand trotzdem einen Weg"]; continue
            want = "gespielt über Vermittler" if goal == "über Vermittler" else "gespielt direkt"
            if t.count(want) != (2 if "rueck" in extra else 1): bad.append(f"nicht „{want}“")
            if ("bittet um Antwort" in t) != (goal == "direkt mit Antwort"): bad.append("Antwort nötig" if "bittet" in t else "ohne Antwort verbunden")
        if goal != "kein Weg":
            worlds = [dict(l.split() for l in open(f"{n.dir}/{f}")) for f in os.listdir(n.dir) if f.startswith("welt-")]
            if len(worlds) != len(guests) + 1 or len({w.get("400") for w in worlds}) != 1 or any(len({w.get(k, v) for w in worlds}) != 1 for k, v in worlds[0].items()) or "verschieden" in "".join(logs.values()): bad.append("Welten ungleich")
        said = lambda t, w: (re.findall(r"([\d.]+) s  " + w, t) or ["–"])
        return not bad, f"{name:12} Lage {(re.findall('Lage (.*)', logs['gastgeber']) or ['–'])[0]:8} nach {said(logs['gastgeber'], 'Lage')[0]:>4} s, Gast verbunden nach {'/'.join(said(t, 'verbunden')[0] for t in guest)} s{', zurück nach ' + said(guest[0], 'zurückgekehrt')[0] + ' s' if 'rueck' in extra else ''}, {goal}" + ("" if not bad else "  ← " + "; ".join(bad))
    except Exception as e: return False, f"{name:12} {type(e).__name__}: {getattr(e, 'stderr', None) or e}"
    finally: n.close()

if __name__ == "__main__":
    names = sys.argv[1:] or list(CASES); fine = True
    with ThreadPoolExecutor(3) as pool:
        for ok, text in pool.map(lambda t: play(t[1], t[0] + 1), enumerate(names)): fine &= ok; print("  ok      " if ok else "  FEHLER  ", text, flush=True)
    print("ALLE NETZE BESTANDEN" if fine else "NICHT ALLE NETZE BESTANDEN"); sys.exit(0 if fine else 1)
