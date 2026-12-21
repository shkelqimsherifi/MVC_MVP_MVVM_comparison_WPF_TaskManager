from pathlib import Path
import zipfile, math
import pandas as pd
import numpy as np
import matplotlib.pyplot as plt
P=Path(__file__).resolve().parent
keys=['DatasetSize','Operation','Pattern']; patterns=['MVC','MVP','MVVM']; ops=['Add','Update','Complete','Filter']; sizes=[3,100,1000,10000]
a=pd.read_csv(P/'table_pooled_latency_all_scenarios.csv'); b=pd.read_csv(P/'table_10000_task_summary.csv'); c=pd.read_csv(P/'table_10k_update_by_independent_run.csv')
def stats(g):
 x=np.sort(g.ElapsedMs.to_numpy()); n=len(x); return pd.Series(dict(N=n,MedianMs=np.median(x),P95Ms=x[math.ceil(.95*n)-1],MeanMs=x.mean(),Above200=(x>200).sum(),LowerMiddle=x[(n-1)//2],UpperMiddle=x[n//2]))
with zipfile.ZipFile(P/'run-01_02_03.zip') as z:
 raw=[]
 for r in range(1,4):
  d=pd.read_csv(z.open(f'run-{r:02}/wpf-ui-samples.csv')); s=pd.read_csv(z.open(f'run-{r:02}/wpf-ui-summary.csv')); d['Run']=r; raw.append(d)
  q=d.groupby(keys).apply(stats,include_groups=False).reset_index(); m=q.merge(s,on=keys,suffixes=('_raw','_summary')); print('RUN',r,len(d),len(s),q.N.unique(), 'summary max errors',[(k,abs(m[k+'_raw']-m[k+'_summary']).max()) for k in ['MedianMs','P95Ms','MeanMs']]); print(z.read(f'run-{r:02}/process.log').decode("utf-16"))
d=pd.concat(raw); q=d.groupby(keys).apply(stats,include_groups=False).reset_index(); m=q.merge(a,on=keys,suffixes=('_raw','_csv')); print('pooled max errors',[(k,abs(m[k+'_raw']-m[k+'_csv']).max()) for k in ['N','MedianMs','P95Ms','MeanMs']]); print('10k subset equal',a[a.DatasetSize==10000].reset_index(drop=True).equals(b)); u=d[(d.DatasetSize==10000)&(d.Operation=='Update')]; v=u.groupby(['Run','Pattern']).apply(stats,include_groups=False).reset_index(); print(v.to_string(index=False)); print('run CSV errors',v.merge(c,on=['Run','Pattern'],suffixes=('_raw','_csv')).assign(err=lambda x:x.MedianMs_raw-x.MedianMs_csv).err.abs().max()); print(q[(q.DatasetSize==10000)&(q.Operation=='Update')].to_string(index=False));
for op in ops:
 x=b[b.Operation==op].set_index('Pattern').MedianMs; print(op, (x/x.MVC-1)*100, 'range',x.max()-x.min())
m.to_csv(P/'wpf_pooled_verification.csv',index=False); v.to_csv(P/'wpf_run_verification.csv',index=False)
# Plot from supplied CSV tables, not manually transcribed values.
plt.rcParams.update({'font.size':11,'axes.grid':False,'pdf.fonttype':42})
def save(fig,name):
 fig.savefig(P/(name+'.png'),dpi=300,bbox_inches='tight'); fig.savefig(P/(name+'.pdf'),bbox_inches='tight'); plt.close(fig)
for metric,title,name in [('MedianMs','Median','median_latency'),('P95Ms','95th-percentile','p95_latency')]:
 fig,axs=plt.subplots(2,2,figsize=(10,6.5),layout='constrained'); fig.suptitle(f'{title} WPF interaction latency by operation and dataset size')
 for ax,op in zip(axs.flat,ops):
  for p in patterns:
   t=a[(a.Operation==op)&(a.Pattern==p)].set_index('DatasetSize').loc[sizes]; ax.plot(range(4),t[metric],marker='o',label=p)
  ax.set(title=op,xlabel='Dataset size (tasks)',ylabel=f'{title} latency (ms)',xticks=range(4),xticklabels=[f'{n:,}' for n in sizes]); ax.grid(axis='y',alpha=.25)
 axs[0,0].legend(ncol=3,loc='lower right'); save(fig,name)
fig,axs=plt.subplots(1,2,figsize=(10,4),layout='constrained'); fig.suptitle('Update latency at 10,000 tasks: typical and tail response'); t=b[b.Operation=='Update'].set_index('Pattern').loc[patterns]
for ax,k,title in zip(axs,['MedianMs','P95Ms'],['Median','95th percentile (p95)']):
 bars=ax.bar(patterns,t[k]); ax.bar_label(bars,fmt='%.1f',padding=3); ax.set(title=title,ylabel='Latency (ms)',ylim=(0,t[k].max()*1.10)); ax.grid(axis='y',alpha=.25)
save(fig,'update_10000_median_p95')
fig,axs=plt.subplots(1,2,figsize=(10,4),layout='constrained'); fig.suptitle('Independent-process variation for 10,000-task Update')
for ax,k,title in zip(axs,['MedianMs','P95Ms'],['Run-level median','Run-level p95']):
 for p in patterns:
  t=c[c.Pattern==p].sort_values('Run'); ax.plot(t.Run,t[k],marker='o',label=p)
 ax.set(title=title,ylabel='Latency (ms)',xticks=[1,2,3],xticklabels=['Run 1','Run 2','Run 3']); ax.grid(axis='y',alpha=.25)
axs[0].legend(); save(fig,'update_run_variation')
