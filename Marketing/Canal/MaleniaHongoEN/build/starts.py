import json,unicodedata
def n(s): return ''.join(c for c in unicodedata.normalize('NFD',s.lower()) if c.isalnum() or c==' ')
w=json.load(open('build/words_es.json',encoding='utf-8'))
toks=[n(t).strip() for _,_,t in w]
keys=[("esto que acabas",0),("malenia es probablemente",0),("antes de nada",0),("pero si hay algo",0),
("y justamente esas",0),("y asi llegamos",0),("sin embargo el",0),("despues de completar",0),
("y como estaba",0),("hasta aca",0),("mi personaje utiliza",0),("y justamente ahi",0),
("despues de varios",0),("y creo que",0),("porque mi idea",0),("porque para mi",0)]
idx=[];pos=0
for k,_ in keys:
    kw=k.split()
    for i in range(pos,len(toks)):
        if toks[i:i+len(kw)]==kw: idx.append(i);pos=i+1;break
    else: idx.append(None); print("MISS",k)
res=[]
for j,i in enumerate(idx):
    end_i=(idx[j+1]-1) if j+1<len(idx) else len(w)-1
    res.append((w[i][0],w[end_i][1]))
    print(f"{j+1:02d} {w[i][0]:7.2f} {w[end_i][1]:7.2f}  dur {w[end_i][1]-w[i][0]:5.1f}")
json.dump(res,open('build/es_par.json','w'))
