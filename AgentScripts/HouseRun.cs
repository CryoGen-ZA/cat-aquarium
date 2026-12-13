using UnityEngine;
using CatQuarium.Shop.Deliveries;
using CatQuarium.Shop.Stock;
var d = Object.FindAnyObjectByType<PlayerDeliveries>();
var board = Object.FindAnyObjectByType<DeliveryBoard>();
var acct = Object.FindAnyObjectByType<CatQuarium.Shop.Economy.BusinessAccount>();
var cc = d.GetComponent<CharacterController>();
string log = "";
for (int i = 0; i < 6; i++)
{
    if (!d.HasJob)
    {
        await Wait.Until(() => board.Count > 0);
        board.RequestAccept(board.Jobs[0].Id);
        await Wait.Until(() => d.HasJob);
    }
    var stop = DeliveryStop.Get(d.StopIndex);
    log += stop.StopName + " ";
    if (stop.StopName.StartsWith("House"))
    {
        int before = acct.Balance;
        if (cc) cc.enabled = false;
        d.transform.position = stop.transform.position;
        if (cc) cc.enabled = true; Physics.SyncTransforms();
        await Wait.Until(() => !d.HasJob);
        return log + "-> delivered on foot to " + stop.StopName + " at " + stop.transform.position + " paid " + (acct.Balance - before);
    }
    d.RequestAbandon();
    await Wait.Until(() => !d.HasJob);
}
return log + " no house job came up";
