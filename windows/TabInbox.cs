using System;
using System.Collections.Generic;
using System.Linq;

sealed record PendingTab(Guid Id,string Url,string Phone,string Name,bool Requested,string Target="");

sealed class TabInbox
{
    // Access only from the receiver's UI dispatcher.
    readonly List<PendingTab> items=new();
    readonly Dictionary<string,string> allowed=new();
    // Called after the list changes so the owner can save it.
    public Action Changed=()=>{};
    public IEnumerable<PendingTab> Items=>items;
    public void Load(IEnumerable<PendingTab> saved)=>items.AddRange(saved.Take(50-items.Count));
    public void Clear(){items.Clear();Changed();}
    public IReadOnlyDictionary<string,string> Allowed=>allowed;
    public bool Remove(Guid id){
        bool removed=items.RemoveAll(x=>x.Id==id)>0;
        if(removed)Changed();
        return removed;
    }
    public void Keep(Guid id){
        int i=items.FindIndex(t=>t.Id==id);
        if(i<0)return;
        items[i]=items[i] with {Requested=false};
        Changed();
    }
    public void Stop(string phone)=>allowed.Remove(phone);
    public void Revoke()=>allowed.Clear();
    public void Allow(PendingTab tab){
        if(tab.Requested && tab.Phone.Length>0)allowed[tab.Phone]=tab.Name;
    }
    public int Receive(PendingTab tab,Action<PendingTab> launch){
        if(tab.Requested && allowed.ContainsKey(tab.Phone)){
            try { launch(tab);return 201; }
            catch { Stop(tab.Phone); }
        }
        if(items.Count>=50)return 409;
        items.Add(tab);
        Changed();
        return tab.Phone.Length==0?200:202;
    }
}
