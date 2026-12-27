using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EmailService.Tests
{
    [TestClass]
    public class SendEmailTests
    {
        [TestMethod]
        public void SendEmailAsync_ValidConfiguration_DeliversExpectedMessage()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(1, server.Messages.Count);
                string message = server.Messages[0];
                StringAssert.Contains(message, "Subject: Immediate Action Required: System Activated");
                StringAssert.Contains(message, "from@example.com");
                StringAssert.Contains(message, "to@example.com");
                StringAssert.Contains(message, "text/html");

                // The body is quoted-printable encoded with soft line breaks.
                string body = message.Replace("=\r\n", string.Empty).Replace("=\n", string.Empty);
                StringAssert.Contains(body, "The system has been switched on.");
                StringAssert.Contains(body, "Thank you, Chitti");
            }
        }

        [TestMethod]
        public void SendEmailAsync_ValidConfiguration_UsesConfiguredEnvelopeAndCredentials()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port))
            {
                SendEmail.SendEmailAsync();

                StringAssert.Contains(server.MailFrom, "from@example.com");
                StringAssert.Contains(server.RcptTo, "to@example.com");
                Assert.AreEqual("user@example.com", server.AuthUsername);
                Assert.AreEqual("secret-password", server.AuthPassword);
            }
        }

        [TestMethod]
        public void SendEmailAsync_MissingUsername_DoesNotConnect()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("SmtpUsername", null))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.ConnectionCount);
                Assert.AreEqual(0, server.Messages.Count);
            }
        }

        [TestMethod]
        public void SendEmailAsync_MissingPassword_DoesNotConnect()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("SmtpPassword", null))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.ConnectionCount);
                Assert.AreEqual(0, server.Messages.Count);
            }
        }

        [TestMethod]
        public void SendEmailAsync_EmptyCredentials_DoesNotConnect()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("SmtpUsername", "").Set("SmtpPassword", ""))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.ConnectionCount);
            }
        }

        [TestMethod]
        public void SendEmailAsync_NoSettingsAtAll_DoesNotThrow()
        {
            using (var settings = new TestSettings())
            {
                SendEmail.SendEmailAsync();
            }
        }

        [TestMethod]
        public void SendEmailAsync_InvalidPort_DoesNotThrowOrSend()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("SmtpPort", "not-a-number"))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.ConnectionCount);
            }
        }

        [TestMethod]
        public void SendEmailAsync_InvalidEnableSsl_DoesNotThrowOrSend()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("SmtpEnableSsl", "maybe"))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.ConnectionCount);
            }
        }

        [TestMethod]
        public void SendEmailAsync_InvalidFromAddress_DoesNotThrowOrSend()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("FromEmail", "not an email"))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.Messages.Count);
            }
        }

        [TestMethod]
        public void SendEmailAsync_MissingFromAddress_DoesNotThrowOrSend()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("FromEmail", null))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.Messages.Count);
            }
        }

        [TestMethod]
        public void SendEmailAsync_MissingToAddress_DoesNotThrowOrSend()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port).Set("ToEmail", null))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.Messages.Count);
            }
        }

        [TestMethod]
        public void SendEmailAsync_ServerRejectsRecipient_DoesNotThrow()
        {
            using (var server = new FakeSmtpServer(rejectRecipients: true))
            using (var settings = new TestSettings().UseServer(server.Port))
            {
                SendEmail.SendEmailAsync();

                Assert.AreEqual(0, server.Messages.Count);
            }
        }

        [TestMethod]
        public void SendEmailAsync_ServerUnreachable_DoesNotThrow()
        {
            int unusedPort;
            using (var server = new FakeSmtpServer())
            {
                unusedPort = server.Port;
            }

            using (var settings = new TestSettings().UseServer(unusedPort))
            {
                SendEmail.SendEmailAsync();
            }
        }

        [TestMethod]
        public void SendEmailAsync_CalledTwice_DeliversTwoMessages()
        {
            using (var server = new FakeSmtpServer())
            using (var settings = new TestSettings().UseServer(server.Port))
            {
                SendEmail.SendEmailAsync();
                SendEmail.SendEmailAsync();

                Assert.AreEqual(2, server.Messages.Count);
            }
        }
    }
}
