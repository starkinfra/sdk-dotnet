using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using StarkInfra;
using Xunit;


namespace StarkInfraTests
{
    public class EventTest
    {
        public readonly string Content = "{\"event\": {\"attempt\": 0, \"created\": \"2026-12-18T19:57:40.294792+00:00\", \"delivered\": null, \"deliveredTo\": [], \"dependencyId\": null, \"id\": \"5228530168758272\", \"log\": {\"created\": \"2026-12-18T19:57:38.282416+00:00\", \"errors\": [], \"id\": \"6633057161314304\", \"request\": {\"amount\": 10000, \"cashAmount\": 100, \"cashierBankCode\": \"32160637\", \"cashierType\": \"merchant\", \"created\": \"2026-12-18T19:57:38.247288+00:00\", \"description\": \"A Lannister always pays his debts\", \"disputeId\": \"\", \"endToEndId\": \"E321606372025121822467iUGqgo0011\", \"externalId\": \"\", \"fee\": 0, \"flow\": \"in\", \"id\": \"4963650352709632\", \"initiatorTaxId\": \"\", \"method\": \"manual\", \"priority\": \"high\", \"reason\": null, \"receiverAccountNumber\": \"00000\", \"receiverAccountType\": \"checking\", \"receiverBankCode\": \"32160637\", \"receiverBranchCode\": \"0001\", \"receiverKeyId\": \"\", \"receiverName\": \"Arya Stark\", \"receiverTaxId\": \"012.345.678-90\", \"reconciliationId\": \"\", \"requested\": \"\", \"senderAccountNumber\": \"00000\", \"senderAccountType\": \"checking\", \"senderBankCode\": \"32160637\", \"senderBranchCode\": \"0000\", \"senderName\": \"jamie Lannister\", \"senderTaxId\": \"114.126.049-23\", \"status\": \"processing\", \"tags\": [], \"updated\": \"2026-12-18T19:57:38.282444+00:00\"}, \"type\": \"processing\"}, \"nextAttemptTime\": \"2026-12-18T19:57:40.294792+00:00\", \"subscription\": \"pix-request.in\", \"workspaceId\": \"4828094443552768\"}}";
        public readonly string GoodSignature = "MEQCIDtq/CWQ2krbcfXEGtUBxRFXYav7BrfirVKh7QXTQaHkAiByxS/LmHyLFHBDsmbFz+v6qbIZYgSAcCkrU4I/WYZ36g==";
        public readonly string BadSignature = "MEYCIQD0oFxFQL0fI6B7oqjwLhkRhkDjrOiD86wjjEKWdzkJbgIhAPNGUUdlNpYBe+npOaHa9WJopzy3WJYl8XJG6f4ek2R/";

        public readonly User user = TestUser.SetDefaultProject();

        [Fact]
        public void ParseWithRightSignature()
        {
            Event parsedEvent = Event.Parse(Content, GoodSignature);
            Assert.NotNull(parsedEvent.ID);
            Assert.NotNull(parsedEvent.Log);
            TestUtils.Log(parsedEvent);
        }

        [Fact]
        public void ParseWithWrongSignature()
        {
            try {
                Event parsedEvent = Event.Parse(Content, BadSignature);
            } catch (StarkCore.Error.InvalidSignatureError e) {
                TestUtils.Log(e);
                return;
            }
            throw new Exception("failed to raise InvalidSignatureError");
        }

        [Fact]
        public void ParseWithMalformedSignature()
        {
            try
            {
                Event parsedEvent = Event.Parse(Content, "something is definitely wrong");
            }
            catch (StarkCore.Error.InvalidSignatureError e)
            {
                TestUtils.Log(e);
                return;
            }
            throw new Exception("failed to raise InvalidSignatureError");
        }
        
        [Fact]
        public void QueryAndAttempt()
        {
            List<Event> events = Event.Query(limit: 2, isDelivered: false).ToList();
            Assert.Equal(2, events.Count);
            foreach (Event eventObject in events)
            {
                List<Event.Attempt> attempts = Event.Attempt.Query(limit: 1, eventIds: new List<string> { eventObject.ID }).ToList();
                foreach (Event.Attempt attempt in attempts)
                {
                    Event.Attempt attemptGet = Event.Attempt.Get(attempt.ID);
                    Assert.Equal(attempt.ID, attemptGet.ID);
                }
            }
        }

        [Fact]
        public void Page()
        {
            List<string> ids = new List<string>();
            List<Event> page;
            string cursor = null;
            for (int i = 0; i < 2; i++)
            {
                (page, cursor) = Event.Page(limit: 2, cursor: cursor);
                foreach (Event entity in page)
                {
                    TestUtils.Log(entity);
                    Debug.Write(entity);
                    Assert.DoesNotContain(entity.ID, ids);
                    ids.Add(entity.ID);
                }
                if (cursor == null)
                {
                    break;
                }
            }
            Assert.True(ids.Count == 4);
        }

        [Fact]
        public void Update()
        {
            List<Event> events = Event.Query(limit: 2, isDelivered: false).ToList();
            Assert.True(2 >= events.Count);

            foreach (Event eventItem in events)
            {
                TestUtils.Log(eventItem);
                Debug.Write(eventItem);
                Assert.NotNull(eventItem.ID);
                Assert.Equal(false, eventItem.IsDelivered);
                Event updatedEvent = Event.Update(id: eventItem.ID, isDelivered: true);
                TestUtils.Log(updatedEvent);
                Debug.Write(updatedEvent);
                Assert.Equal(true, updatedEvent.IsDelivered);
            }
        }

        [Fact]
        public void GetAndCancel()
        {
            List<Event> events = Event.Query(limit: 2, isDelivered: false).ToList();
            Assert.True(2 >= events.Count);

            Event eventItem = events.First();
            TestUtils.Log(eventItem);
            Debug.Write(eventItem);
            Assert.NotNull(eventItem.ID);
            Event getEventItem = Event.Get(eventItem.ID);
            Assert.Equal(getEventItem.ID, eventItem.ID);
            TestUtils.Log(getEventItem);
            Debug.Write(getEventItem);
            Event canceledEventItem = Event.Delete(id: eventItem.ID);
            Assert.Equal(canceledEventItem.ID, eventItem.ID);
            TestUtils.Log(canceledEventItem);
            Debug.Write(canceledEventItem);
        }
    }
}
