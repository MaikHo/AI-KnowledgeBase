"""Independent formula oracle, without ML.NET or a model runtime."""
from dataclasses import dataclass, replace
from math import log2
from struct import pack, unpack


def f32(n):
    return unpack('f', pack('f', n))[0]


@dataclass(frozen=True)
class Row:
    label: bool
    score: float
    probability: float
    predicted: bool


def row(label, score, probability, predicted):
    return Row(label, f32(score), f32(probability), predicted)


base = [row(False,-1,.1,False), row(False,.2,.2,True), row(True,0,.8,False), row(True,.9,.9,True)]
correct = [replace(r,predicted=r.label) for r in base]
inverse = [replace(r,predicted=not r.label) for r in base]
flipped = [replace(r,probability=f32(1-r.probability)) for r in correct]
shifted = [replace(r,score=f32(r.score+2)) for r in correct]
zero = [row(False,0,.1,True),row(True,.9,.9,True)]

for name,rows in [('baseline',base),('correct-labels',correct),('inverse-labels',inverse),('inverse-probability',flipped),('shifted-score',shifted),('zero-score',zero)]:
    accuracy = sum(r.label == r.predicted for r in rows)/len(rows)
    raw = sum(r.label == (r.score > 0) for r in rows)/len(rows)
    tp=sum(r.label and r.score > 0 for r in rows)
    fp=sum(not r.label and r.score > 0 for r in rows)
    fn=sum(r.label and r.score <= 0 for r in rows)
    pos=[r.score for r in rows if r.label]
    neg=[r.score for r in rows if not r.label]
    auc=sum((a>b)+.5*(a==b) for a in pos for b in neg)/(len(pos)*len(neg))
    loss=sum(-log2(r.probability if r.label else 1-r.probability) for r in rows)/len(rows)
    print(f'{name}: label-accuracy={accuracy:.2f}; raw-accuracy={raw:.2f}; calibrated-accuracy={raw:.2f}; precision={tp/(tp+fp):.2f}; recall={tp/(tp+fn):.2f}; auc={auc:.2f}; logloss={loss:.6f}')
