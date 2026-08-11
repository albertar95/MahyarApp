using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mahyar.Domain.Common
{
    public abstract class AggregateRoot<TId> : Entity<TId>
    {
        protected AggregateRoot(TId id)
            : base(id)
        {
        }

        protected void RaiseDomainEvent(DomainEvent domainEvent)
        {
            AddDomainEvent(domainEvent);
        }
    }
}
