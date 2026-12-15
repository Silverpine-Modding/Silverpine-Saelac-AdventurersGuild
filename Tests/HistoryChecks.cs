using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace AdventurersGuild.Checks;

internal static class HistoryChecks
{
    internal static IEnumerator Exercise(Charter c,NeuralNPC rep,NeuralNPC worker)
    {
        string workerKey=Guild.Key(worker);
        for (int i=0;i<1000;i++)
        {
            c.Jobs.Add(new Contract {
                Stage=Stage.Closed, Work=Work.Survey, Region="Forest (2, 2)", X=2, Y=2,
                Worker=workerKey, WorkerName=worker.GetFinalName(), Paid=true, Gold=36,
                Issuer=Guild.GuildId, Beneficiary=Guild.GuildId, ClientName="Guild", RecipientName="Guild"
            });
        }
        c.NextDispatch=int.MaxValue;
        var setTurn=(Action<WorldInfoManager,int>)AccessTools.PropertySetter(typeof(WorldInfoManager),"TotalTurnCount")
            .CreateDelegate(typeof(Action<WorldInfoManager,int>));
        void Turn()
        {
            setTurn(WorldInfoManager.Instance,Guild.Now+1);
            Expeditions.Tick();
        }
        for (int i=0;i<5;i++) Turn();
        var watch=Stopwatch.StartNew();
        for (int i=0;i<100;i++) Turn();
        watch.Stop();
        using var stream=new MemoryStream();
        using var writer=new BinaryWriter(stream);
        GuildStore.Instance.Serialize(writer);
        Runner.Verify(c.Jobs.Count==1005 && c.PlayerMerit==0,
            $"100 idle turns with 1,000 paid NPC jobs: {watch.Elapsed.TotalMilliseconds:F1} ms. Charter: {stream.Length:N0} bytes.");
        Runner.Verify(c.CurrentJobs.Count==5 && c.PendingRewards==null,"Closed jobs stay out of turn processing without Companion Party");
        GuildWindow.Visit(null,true);
        var window=Object.FindObjectOfType<GuildWindow>();
        Button Button(string title)=>window.GetComponentsInChildren<Button>().Single(b=>b.name==title);
        bool Has(string title)=>window.GetComponentsInChildren<TextMeshProUGUI>().Any(t=>t.text==title);
        Button("Journal").onClick.Invoke();
        Runner.Verify(Has("Page 1 of 84") && window.GetComponentsInChildren<TextMeshProUGUI>().Count(t=>t.text=="Survey Forest (2, 2)")==12,
            "Opening a large journal builds only the first twelve notices");
        Button("Older").onClick.Invoke();
        Runner.Verify(Has("Page 2 of 84"),"The previous page of records is accessible");
        Button("Newer").onClick.Invoke();
        Runner.Verify(Has("Page 1 of 84"),"The newest entries can be revisited");
        GuildWindow.CloseActive();
        var original=c.Jobs.First(j=>j.Work==Work.Survey);
        original.Worker=workerKey; original.Stage=Stage.Active; original.WorkerName=worker.GetFinalName();
        Runner.Verify(Plugin.Brief(worker,"").Contains(original.Title),"Newer historical jobs cannot displace a current expedition from the worker's prompt");
        original.Stage=Stage.Closed;
        var delivery=Guild.Offer(Work.Courier,null,null,1,9,Guild.GuildId,workerKey);
        delivery.Stage=Stage.Active; delivery.Worker=Guild.PlayerId; delivery.WorkerName=Player.Instance.playerName;
        c.Jobs.Add(delivery);
        Runner.MoveNear(worker);
        Guild.PlayerAction(delivery,worker);
        delivery.Beneficiary="custom:Missing";
        delivery.Due=Guild.Now-3000;
        Turn();
        Runner.Verify(delivery.Stage==Stage.Returning && GuildWindow.Instructions(delivery).Contains("Parcel delivered"),
            "A handoff remains payable when the recipient later leaves");
        Runner.MoveNear(rep);
        int gold=Guild.Bag.gold;
        Guild.PlayerAction(delivery,rep); Guild.PlayerAction(delivery,rep);
        Runner.Verify(delivery.Paid && Guild.Bag.gold==gold+9,"A late courier turn-in pays exactly once");
        var parent=Guild.Offer(Work.Survey,Guild.Regions.First(),null,1,25,Guild.GuildId,Guild.GuildId);
        parent.Stage=Stage.Stranded; parent.Worker=workerKey; parent.WorkerName=worker.GetFinalName();
        c.Jobs.Add(parent);
        var rescue=Guild.Offer(Work.Rescue,Guild.Regions.First(),null,1,35,Guild.GuildId,workerKey);
        rescue.Parent=parent.Id; rescue.Patient=workerKey; rescue.Stage=Stage.Travelling; rescue.Worker="custom:Absent";
        c.Jobs.Add(rescue); Expeditions.Fail(rescue);
        Turn();
        Runner.Verify(parent.Stage==Stage.Active && rescue.Stage==Stage.Failed,"A failed rescue releases its parent expedition");
        parent.Stage=Stage.Stranded;
        var second=Guild.Offer(Work.Rescue,Guild.Regions.First(),null,1,35,Guild.GuildId,workerKey);
        second.Parent=parent.Id; second.Patient=workerKey; second.Stage=Stage.Escorting; second.Worker=Guild.PlayerId;
        c.Jobs.Add(second);
        Expeditions.CompleteField(second);
        Expeditions.Fail(parent);
        Turn();
        Runner.MoveNear(rep);
        gold=Guild.Bag.gold;
        Guild.PlayerAction(second,rep); Guild.PlayerAction(second,rep);
        Runner.Verify(second.Paid && Guild.Bag.gold==gold+second.Gold,"A later failed expedition cannot revoke a completed rescue payout");
        CheckPayments(c,workerKey,Turn);
        yield break;
    }

    private static void CheckPayments(Charter c,string workerKey,Action turn)
    {
        int attempts=0;
        int successes=0;
        var retry=c.Jobs.First(j=>j.Paid && j.Named);
        PartyBridge.Pay=(npc,id,gold,prize)=>{
            attempts++;
            if (id==retry.Id && attempts==1) return false;
            successes++;
            return true;
        };
        try
        {
            // Simulate the first receipt failing, while all later receipts succeed.
            turn(); turn();
            Runner.Verify(attempts==1000 && successes==999 && c.PendingRewards.Count==1,"Only outstanding payments are queued for another attempt");
            for (int i=0;i<WorldInfoManager.DAY_TURN_LENGTH/24;i++) turn();
            var job=Guild.Offer(Work.Survey,Guild.Regions.First(),null,1,45,Guild.GuildId,Guild.GuildId);
            job.Stage=Stage.Returning; job.Worker=workerKey; job.WorkerName=Guild.Name(workerKey);
            c.Jobs.Add(job);
            Guild.Settle(job); turn(); turn();
            Runner.Verify(attempts==1002 && successes==1001 && c.PendingRewards.Count==0,
                "One retry and one new payment succeed without replaying completed receipts");
            var delivery=Guild.Offer(Work.Procurement,Guild.Regions.First(),"Lavender",2,10,Guild.PlayerId,workerKey);
            delivery.Stage=Stage.Delivered; delivery.Remaining=2;
            int transfers=0;
            PartyBridge.Pay=(npc,id,gold,prize)=>{
                if (++transfers==2) throw new IOException("Simulated failure during guild delivery");
                return true;
            };
            Guild.Collect(delivery);
            Runner.Verify(delivery.Remaining==1 && delivery.Stage==Stage.Delivered,"A failed Companion Party transfer keeps undelivered goods at the counter");
            Guild.Collect(delivery); Guild.Collect(delivery);
            Runner.Verify(transfers==3 && delivery.Stage==Stage.Closed,"Retry sends only the remaining item, once");
        }
        finally { PartyBridge.Pay=null; }
    }
}
