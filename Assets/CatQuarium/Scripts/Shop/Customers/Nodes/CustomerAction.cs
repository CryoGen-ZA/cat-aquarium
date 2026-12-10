using System;
using Unity.Behavior;
using Action = Unity.Behavior.Action;

namespace CatQuarium.Shop.Customers.Nodes
{
    /// <summary>
    /// A node of the customer graph. The work is done by the <see cref="Customer"/> on the same object, so the graph only
    /// holds the order of things.
    /// </summary>
    [Serializable]
    public abstract class CustomerAction : Action
    {
        private Customer _customer;

        protected override Status OnStart()
        {
            if (_customer == null && !GameObject.TryGetComponent(out _customer)) return Status.Failure;

            return ToStatus(Begin(_customer));
        }

        protected override Status OnUpdate()
        {
            return ToStatus(Tick(_customer));
        }

        /// Called as the node starts. Return Running to be ticked until done.
        protected abstract Progress Begin(Customer customer);

        protected virtual Progress Tick(Customer customer)
        {
            return Progress.Done;
        }

        private static Status ToStatus(Progress progress)
        {
            switch (progress)
            {
                case Progress.Running: return Status.Running;
                case Progress.Done: return Status.Success;
                default: return Status.Failure;
            }
        }
    }
}
