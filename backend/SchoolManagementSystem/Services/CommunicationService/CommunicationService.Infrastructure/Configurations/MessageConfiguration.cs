using CommunicationService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.Configurations
{
    public class MessageConfiguration:IEntityTypeConfiguration<Message>
    {
        public void Configure(EntityTypeBuilder<Message> builder)
        {
            builder.ToTable("Messages");
            builder.HasKey(x => x.MessageId);
            builder.Property(x => x.MessageContent).IsRequired();
            builder.Property(x => x.MessageConversationId).IsRequired();
            builder.Property(x => x.SenderUserId).IsRequired();
            builder.Property(x => x.MessageType).IsRequired();
            builder.Property(x => x.MessageSentAt).IsRequired();
            builder.Property(x => x.MessageEditAt).IsRequired(false);
            builder.Property(x => x.MessageDelAt).IsRequired(false);
            builder.HasOne(x => x.messageConversation).WithMany(x => x.Messages).HasForeignKey(x => x.MessageConversationId).OnDelete(DeleteBehavior.Cascade);




        }
    }
}
