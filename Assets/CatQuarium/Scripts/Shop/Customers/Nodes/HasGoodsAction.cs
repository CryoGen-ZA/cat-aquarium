using System;
using Unity.Behavior;
using Unity.Properties;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// Customer graph node: has goods.
    [Serializable, GeneratePropertyBag]
    [NodeDescription(name: "Has goods", story: "Has goods", category: "Action/Customer",
        id: "5b623f3fad1383dcb447d4ff96b95253")]
    public partial class HasGoodsAction : CustomerAction
    {
        protected override Progress Begin(Customer customer)
        {
            return customer.HasGoods();
        }
    }
}
