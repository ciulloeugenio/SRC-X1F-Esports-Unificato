namespace PedalCalibrator3Axis.Services;

// One instance per serial session. All calls are serialized by PedalComm.
public sealed class CalibrationSave
{
    int pending;
    bool dirty, writing, rejected;
    long due, deadline;
    public bool TimedOut(long now) => (pending>0 || writing) && now>=deadline;
    public void Sent(long now)
    {
        if(pending==0)rejected=false;
        pending++;
        deadline=now+3000;
        due=now+1500;
    }
    public void Accepted(bool ok)
    {
        if(pending==0)return;
        pending--;
        rejected |= !ok;
        dirty = !rejected;
    }
    public bool Begin(long now,bool immediate=false)
    {
        if(writing || pending!=0 || (!immediate && (!dirty || now<due)))return false;
        writing=true;
        deadline=now+3000;
        dirty=false;
        return true;
    }
    public void Completed(bool ok,long now)
    {
        if(!writing)return;
        writing=false;
        if(!ok){dirty=true;due=now+1500;}
    }
    public bool FlushOnClose => !writing && !rejected && (dirty || pending>0);
}
