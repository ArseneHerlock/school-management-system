using CommunicationService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.Persistence
{
    public class CommunicationDbContext:DbContext
    {
        public CommunicationDbContext(DbContextOptions<CommunicationDbContext> options) : base(options) { }

        public DbSet<MessageConversation> MessageConversations { get; set; }
        public DbSet<Message> Messages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(CommunicationDbContext).Assembly);
        }
    }
}
