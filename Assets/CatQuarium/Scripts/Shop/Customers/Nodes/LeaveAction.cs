using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: leave.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Leave", story: "Leave", category: "Action/Customer",
        id: "fa069027ccb06b444423425cac21fdef")]
    public partial class LeaveAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginLeave();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickLeave();
        }
    }
}
