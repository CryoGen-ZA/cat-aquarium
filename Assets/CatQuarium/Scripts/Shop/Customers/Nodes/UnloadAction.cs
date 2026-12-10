using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: unload onto counter.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Unload onto counter", story: "Unload onto counter", category: "Action/Customer",
        id: "efac32c0b3d1d3cc5a8b7c3374e59b9a")]
    public partial class UnloadAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.BeginUnload();
        }

        protected override Progress Tick(Customer customer)
        {
            return customer.TickUnload();
        }
    }
}
