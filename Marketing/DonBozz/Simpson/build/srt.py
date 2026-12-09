"""Write the .srt for the final video (narration timed by words + hand-cleaned clip dialogue)."""
import re
import sys

sys.argv = ["build.py"]
src = open(__file__.replace("srt.py", "build.py"), encoding="utf-8").read()
exec(src.split("# ---------------------------------------------------------------- render segments")[0])

CLIPS = {  # (src, start) -> [(offset_from_clip_start, end_offset, text)]
    ("INSP", 63.4): [(0.2, 1.5, "¡Descansaba mis ojos!"), (1.6, 4.9, "Bien hecho. Un empleado descansado\nes un empleado alerta.")],
    ("BURNS", 43.2): [(0.0, 1.9, "¿Quién es este cretino?"), (1.9, 6.3, "Llevo diez años aquí\ny mi jefe no sabe mi nombre.")],
    ("QUIEN", 1.3): [(0.2, 1.8, "Smithers, ¿quién es ese ignorante?"), (1.9, 3.5, "Smithers, ¿quién es ese cretino?"),
                     (3.5, 5.6, "¿Quién es ese bodoque? ¿Quién es ese sandío…?")],
    ("PIDE", 33.2): [(0.0, 1.9, "Bien, escúcheme, señor importante."),
                     (2.0, 7.0, "Si está buscando el tipo de empleado que aguanta abusos\ny nunca trata de defenderse, yo soy el indicado."),
                     (7.9, 11.5, "Puede tratarme como basura y seguiré\nlamiendo sus zapatos como si fueran helado."),
                     (12.1, 14.4, "Y si eso no le gusta, puedo cambiar.")],
    ("PIDE", 51.3): [(0.2, 3.0, "Me agrada su actitud: enérgico pero sumiso.")],
    ("MAG", 17.2): [(0.1, 1.9, "¿Por qué no hay fotos de Maggie?")],
    ("REN", 0.0): [(0.0, 6.9, "Me oyó: dije que renuncio, Monty.\nY como renuncio, puedo hacer todo lo que yo quiera."), (7.0, 7.8, "No me diga.")],
    ("REN", 29.5): [(0.2, 1.3, "¡Cabeza de bongó!"), (5.7, 10.4, "Debería resistirme,\npero ese ritmo me paraliza.")],
    ("REN", 53.4): [(0.1, 3.3, "¡Esto es por haberme tenido empleado ocho años!")],
    ("REN", 63.9): [(0.2, 3.3, "Adiós para siempre, trabajo pesado y monótono."), (4.7, 7.3, "Ahora, un buen trabajo en el paraíso.")],
    ("BOLF", 14.3): [(0.1, 4.1, "Es cierto, es pequeño el salario,\npero no estoy por el dinero.")],
    ("BOLF", 27.6): [(0.1, 2.8, "Me encanta trabajar en los bolos.")],
    ("MAG", 238.2): [(0.1, 3.1, "Por cierto, felicidades por tu nuevo trabajo, Homero."), (3.1, 4.5, "¿Nuevo trabajo?"),
                     (4.9, 6.4, "Marge… ¿estás embarazada?"), (6.7, 8.4, "¡No!")],
    ("MAG", 250.4): [(0.3, 1.9, "¿Estás embarazada?"), (2.3, 5.3, "¡No, no! ¡Ay, ay, ay, qué desgracia!")],
    ("MAG", 255.8): [(0.5, 1.9, "¿Embarazada otra vez?"), (2.2, 5.5, "¡Ay, ay, ay, no! ¡Ay, qué desgracia!")],
    ("MAG", 261.6): [(0.3, 3.9, "Ay, estás embarazada. Vas a tener un bebé."), (4.5, 6.5, "Todos mis planes financieros se arruinan."),
                     (7.1, 10.8, "¡Estamos perdidos, perdidos!")],
    ("MAG", 274.2): [(0.1, 3.8, "El boliche no está dando suficiente\npara pagar un aumento ahora.")],
    ("MAG", 318.4): [(0.1, 2.9, "Necesitaba dinero para mantener a mi creciente familia,"),
                     (3.0, 6.4, "y solo había un lugar donde\nun hombre como yo podía ganarlo.")],
    ("MAG", 325.6): [(12.0, 14.1, "¿Sí? ¿Viene por primera vez?"), (14.6, 17.2, "No. Renuncié y vengo a pedir mi empleo de nuevo."),
                     (17.7, 18.9, "¡Por ahí!"), (19.3, 20.1, "Suplicantes.")],
    ("MAGH", 36.8): [(0.2, 1.9, "Así que vuelve arrastrándose, ¿eh?"), (3.5, 6.8, "Una actitud sensata sería\nno hacer escándalo al respecto."),
                     (7.7, 10.0, "Gracias por devolverme mi empleo.")],
    ("HAZ", 7.6): [
                   (0.0, 1.6, "Disculpe, señores… Placa."),
                   (1.8, 7.8, "Ah, sí. Una placa especial desmotivadora\npara acabar con lo que le queda de espíritu."),
                   (8.5, 11.9, "Porque ahora, sabe: está aquí para siempre."), (14.7, 16.7, "No lo olvide: está aquí para siempre.")],
    ("MAGH", 78.6): [(0.2, 2.9, "Nunca he sido tan infeliz en toda mi vida,"), (3.7, 5.4, "pero no debo desquitarme con mi familia."),
                     (5.9, 8.4, "Tengo que soportar la carga yo solo.")],
    ("MAGH", 162.7): [(0.0, 0.8, "¿Una niña?"), (1.7, 3.7, "Marge, tenemos una preciosa bebita."), (4.6, 6.2, "Mira… No, no es una bebita."),
                      (6.7, 9.3, "Es la bebita más hermosa de todo el mundo.")],
    ("APU", 109.6): [(0.1, 2.9, "Hay un tonto animal al que amo\nmás que a ese caballo.")],
    ("APU", 115.5): [(0.2, 1.8, "Me refiero a ti, tontito.")],
    ("MAGH", 148.6): [(0.3, 2.3, "Homero, creo que alguien te saluda."), (3.5, 4.2, "Hola."), (6.4, 9.4, "¡Ay, es un niño! ¡Ay, qué niño!"),
                      (10.5, 12.9, "Es el cordón umbilical. Es niña."), (14.1, 14.9, "¿Una niña?"),
                      (15.8, 17.8, "Marge, tenemos una preciosa bebita."), (18.7, 20.3, "Mira… No, no es una bebita."),
                      (20.8, 23.4, "Es la bebita más hermosa de todo el mundo.")],
    ("MAGH", 191.5): [(0.2, 0.9, "¿Y por qué no hay fotos?"),
                      (1.4, 2.2, "Ah, sí hay fotos."), (3.5, 5.4, "Las tengo donde más las necesito.")],
    ("LBEBE", 7.6): [(0.1, 2.5, "Mira, Homero: Lisa está dando sus primeros pasos."), (3.7, 5.1, "¿La estás grabando? —Sí."),
                     (5.7, 6.4, "Lo veo después.")],
    ("LBEBE", 28.8): [(0.2, 1.6, "Con razón me odia."), (3.0, 5.6, "Ni siquiera noté que estaba viva.")],
    ("PREST", 37.0): [(0.1, 1.5, "¿Eso es verdad?"), (1.7, 2.9, "¿O planea comérselo?"),
                      (3.0, 6.0, "¡No! Lo quiero para regalárselo a mi hija,\nporque ya no me ama.")],
    ("LECH", 17.0): [(0.2, 4.7, "Trabajo de 12 a 8. Vengo a casa.\nDuermo cinco minutos. Desayuno. Duermo seis minutos más."),
                     (5.2, 9.4, "Me baño. Tengo diez minutos para recibir el amor de Lisa\ny llego a la planta fresco como una lechuga."),
                     (10.8, 12.5, "¡Ay, caramba! Ya lo mató.")],
    ("APU", 0.0): [(0.0, 1.8, "¡Necesito dinero!"), (2.7, 8.5, "Bueno, si necesita dinero debió ponerme una pistola\nen la cabeza… o mejor, preguntar por mi anuncio."),
                   (9.5, 10.2, "¿Quiere un empleado?"), (10.3, 14.0, "Sí, necesitamos a alguien para el maravilloso\nturno de 12 a 8 de la mañana."),
                   (14.4, 15.0, "Yo soy el indicado.")],
    ("APU", 96.5): [(0.2, 1.4, "Papá, no tienes que hacer esto."), (1.9, 2.9, "Tengo que hacerlo, Lisa."),
                    (3.5, 5.9, "Mira, los adultos usan algo\nque se llama dinero."), (6.7, 9.3, "Papá, entiendo el sacrificio que has hecho por mí."),
                    (10.3, 11.6, "Por eso devolví el caballo."), (12.1, 12.9, "¿En serio?"),
                    (13.3, 15.9, "Hay un tonto animal al que amo\nmás que a ese caballo."), (16.5, 18.3, "¡Ay, no! ¿Ahora qué quieres, un hipopótamo?"),
                    (19.3, 20.9, "Me refiero a ti, tontito.")],
}


def chunks(text):
    text = text.replace('"', "")
    sents = re.findall(r"[^.?!…:]+[.?!…:]*\s*", text)
    out = []
    for s in sents:
        s = s.strip()
        if not s:
            continue
        words = s.split()
        cur = []
        for w in words:
            if len(" ".join(cur + [w])) > 84 and cur:
                out.append(" ".join(cur))
                cur = []
            cur.append(w)
        if cur:
            out.append(" ".join(cur))
    return out


def wrap(s):
    if len(s) <= 42:
        return s
    w = s.split()
    best = min(range(1, len(w)), key=lambda i: abs(len(" ".join(w[:i])) - len(" ".join(w[i:]))))
    return " ".join(w[:best]) + "\n" + " ".join(w[best:])


cues = []
for it in items:
    if it["kind"] == "NARR":
        tk = TAKES[it["take"]]
        p = it["para"]
        idxs = [k for k, o in enumerate(tk["owner"]) if o == p]
        pos = 0
        for ch in chunks(tk["paras"][p]):
            n = len(norm(ch))
            if n == 0:
                continue
            a = tk["t_of"](idxs[pos]) - tk["spans"][p][0]
            b = tk["t_of"](idxs[min(pos + n, len(idxs)) - 1], end=True) - tk["spans"][p][0]
            pos += n
            cues.append([it["t0"] + max(0, a), it["t0"] + b + 0.15, wrap(ch)])
    elif it["kind"] == "CLIP":
        lines = []  # every known line of this source, in absolute source time, that falls inside the clip
        for (ksrc, kst), lst in CLIPS.items():
            if ksrc != it["src"]:
                continue
            for (a, b, txt) in lst:
                if it["s"] - 0.3 <= kst + a < it["e"] - 0.3 and (kst + a, txt) not in [(x[0], x[2]) for x in lines]:
                    lines.append((kst + a, kst + b, txt))
        for (a, b, txt) in [(x - it["s"], y - it["s"], t) for x, y, t in lines]:
            a = max(0.0, a)
            cues.append([it["t0"] + a, it["t0"] + min(b, it["dur"]), txt])
cues.sort()
for i in range(len(cues) - 1):  # no overlaps, min 0.8 s
    cues[i][1] = min(max(cues[i][1], cues[i][0] + 0.8), cues[i + 1][0] - 0.02)


def st(x):
    ms = int(round(x * 1000))
    return f"{ms // 3600000:02d}:{ms // 60000 % 60:02d}:{ms // 1000 % 60:02d},{ms % 1000:03d}"


out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(PROJ, "Homero_DonBozz.es.srt")
with open(os.path.join(PROJ, "Homero_DonBozz.es.srt"), "w", encoding="utf-8") as fh:
    for i, (a, b, t) in enumerate(cues, 1):
        fh.write(f"{i}\n{st(a)} --> {st(b)}\n{t}\n\n")
print(len(cues), "cues")
