using System;
using System.Reflection;
using System.Timers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EmailService.Tests
{
    [TestClass]
    public class EmailServiceTests
    {
        [TestMethod]
        public void Constructor_SetsServiceName()
        {
            using (var settings = new TestSettings())
            using (var service = new EmailService())
            {
                Assert.AreEqual("EmailService", service.ServiceName);
            }
        }

        [TestMethod]
        public void Constructor_SendsEmailImmediately()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port))
            using (var service = new EmailService())
            {
                Assert.AreEqual(1, server.Messages.Count);
            }
        }

        [TestMethod]
        public void Constructor_WithoutCredentials_DoesNotThrow()
        {
            using (var settings = new TestSettings())
            using (var service = new EmailService())
            {
                Assert.IsNotNull(service);
            }
        }

        [TestMethod]
        public void OnTimer_SendsEmail()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings())
            using (var service = new EmailService())
            {
                settings.UseServer(server.Port);

                service.OnTimer(null, CreateElapsedEventArgs());

                Assert.AreEqual(1, server.Messages.Count);
            }
        }

        [TestMethod]
        public void OnTimer_WhenSendingFails_DoesNotThrow()
        {
            using (var settings = new TestSettings())
            using (var service = new EmailService())
            {
                settings.UseServer(1).Set("SmtpPort", "invalid");

                service.OnTimer(new object(), CreateElapsedEventArgs());
            }
        }

        [TestMethod]
        public void OnStart_DoesNotThrow()
        {
            using (var settings = new TestSettings())
            using (var service = new EmailService())
            {
                Invoke(service, "OnStart", new object[] { new string[0] });
            }
        }

        [TestMethod]
        public void OnStop_DoesNotThrow()
        {
            using (var settings = new TestSettings())
            using (var service = new EmailService())
            {
                Invoke(service, "OnStop", new object[0]);
            }
        }

        private static void Invoke(EmailService service, string method, object[] args)
        {
            MethodInfo info = typeof(EmailService).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, method + " should exist.");
            info.Invoke(service, args);
        }

        // ElapsedEventArgs has no public constructor.
        private static ElapsedEventArgs CreateElapsedEventArgs()
        {
            return (ElapsedEventArgs)Activator.CreateInstance(
                typeof(ElapsedEventArgs),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[] { 0, 0 },
                null);
        }
    }
}
