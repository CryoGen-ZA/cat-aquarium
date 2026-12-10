using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: wait for scanning.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Wait for scanning", story: "Wait for scanning", category: "Action/Customer",
        id: "f99ddfebb5410000e13852de9f43fab4")]
    public partial class WaitForScanningAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginScanning();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickScanning();
        }
    }
}
