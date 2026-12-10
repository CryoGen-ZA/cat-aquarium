using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: give up.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Give up", story: "Give up", category: "Action/Customer",
        id: "5257bfca461f6cfa23067a0c3cea9d14")]
    public partial class GiveUpAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.GiveUp();
        }
    }
}
