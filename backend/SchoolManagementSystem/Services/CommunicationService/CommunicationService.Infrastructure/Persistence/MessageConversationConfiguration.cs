using CommunicationService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.Configurations
{
    public class MessageConversationConfiguration:IEntityTypeConfiguration<MessageConversation>
    {
        public void Configure(EntityTypeBuilder<MessageConversation> builder)
        {
            builder.ToTable("MessageConversations");
            builder.HasKey(x=>x.MessageConversationId);
            builder.Property(x => x.UserAId).IsRequired();
            builder.Property(x => x.UserBId).IsRequired();
            builder.Property(x => x.ConversationCreatedAt).IsRequired();
            builder.Property(x => x.LastMessageSentAt).IsRequired(false);

        }
    }
}
