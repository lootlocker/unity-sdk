using System;
using System.Collections;
using System.Collections.Generic;
using LootLocker;
using LootLocker.LootLockerEnums;
using LootLocker.Requests;
using LootLockerTestConfigurationUtils;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LootLockerTests.PlayMode
{
    /// <summary>
    /// Cancelling or superseding a remote session must take effect synchronously. A deferred
    /// cancellation used to deliver a stale Cancelled completion while the next session was
    /// already running, which callers could not tell apart from a real result.
    /// </summary>
    public class RemoteSessionCancellationTests
    {
        private LootLockerTestGame gameUnderTest = null;
        private LootLockerConfig configCopy = null;
        private static int TestCounter = 0;
        private bool SetupFailed = false;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            TestCounter++;
            configCopy = LootLockerConfig.current;
            Debug.Log($"##### Start of {this.GetType().Name} test no.{TestCounter} setup #####");

            if (!LootLockerConfig.ClearSettings())
            {
                Debug.LogError("Could not clear LootLocker config");
            }

            bool gameCreationCallCompleted = false;
            LootLockerTestGame.CreateGame(testName: this.GetType().Name + TestCounter + " ", onComplete: (success, errorMessage, game) =>
            {
                if (!success)
                {
                    Debug.LogError(errorMessage);
                    SetupFailed = true;
                }
                gameUnderTest = game;
                gameCreationCallCompleted = true;
            });
            yield return new WaitUntil(() => gameCreationCallCompleted);
            if (SetupFailed) { yield break; }

            gameUnderTest?.SwitchToStageEnvironment();

            bool enableGuestLoginCallCompleted = false;
            gameUnderTest?.EnableGuestLogin((success, errorMessage) =>
            {
                if (!success)
                {
                    Debug.LogError(errorMessage);
                    SetupFailed = true;
                }
                enableGuestLoginCallCompleted = true;
            });
            yield return new WaitUntil(() => enableGuestLoginCallCompleted);
            if (SetupFailed) { yield break; }

            // Best effort: the assertions below only need the process to be registered, which
            // happens synchronously, so a game that cannot enable remote login still exercises
            // the cancellation contract.
            bool enableRemoteLoginCallCompleted = false;
            LootLockerTestPlatform.UpdatePlatform("remote", true, new Dictionary<string, object>(),
                (success, errorMessage, platform) =>
                {
                    if (!success)
                    {
                        Debug.LogWarning($"Could not enable remote login for the test game: {errorMessage}");
                    }
                    enableRemoteLoginCallCompleted = true;
                });
            yield return new WaitUntil(() => enableRemoteLoginCallCompleted);

            Assert.IsTrue(gameUnderTest?.InitializeLootLockerSDK(), "Failed to initialize LootLocker");

            bool sessionCompleted = false;
            LootLockerSDKManager.StartGuestSession(Guid.NewGuid().ToString(), response =>
            {
                SetupFailed |= !response.success;
                sessionCompleted = true;
            });
            yield return new WaitUntil(() => sessionCompleted);
            if (SetupFailed) { yield break; }

            Debug.Log($"##### Start of {this.GetType().Name} test no.{TestCounter} test case #####");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Debug.Log($"##### End of {this.GetType().Name} test no.{TestCounter} test case #####");
            if (gameUnderTest != null)
            {
                bool gameDeletionCallCompleted = false;
                gameUnderTest.DeleteGame(((success, errorMessage) =>
                {
                    if (!success) { Debug.LogError(errorMessage); }
                    gameUnderTest = null;
                    gameDeletionCallCompleted = true;
                }));
                yield return new WaitUntil(() => gameDeletionCallCompleted);
            }
            LootLockerStateData.ClearAllSavedStates();
            LootLockerConfig.CreateNewSettings(configCopy);
            Debug.Log($"##### End of {this.GetType().Name} test no.{TestCounter} tear down #####");
        }

        [UnityTest, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public IEnumerator RemoteSession_CancellingDeliversCancelledBeforeReturning()
        {
            Assert.IsFalse(SetupFailed, "Failed to setup game");

            // Given
            var firstSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            Guid firstProcessGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response => firstSessionCompletions.Add(response.lease_status));

            Assert.AreNotEqual(Guid.Empty, firstProcessGuid, "No remote session process was started");

            // When
            LootLockerSDKManager.CancelRemoteSessionProcess(firstProcessGuid);

            // Then: the completion is delivered synchronously, before the cancel call returns.
            Assert.AreEqual(1, firstSessionCompletions.Count, "Cancelling did not deliver a completion synchronously");
            Assert.AreEqual(LootLockerRemoteSessionLeaseStatus.Cancelled, firstSessionCompletions[0]);

            // And cancelling again is a no-op rather than a second completion.
            LootLockerSDKManager.CancelRemoteSessionProcess(firstProcessGuid);
            Assert.AreEqual(1, firstSessionCompletions.Count, "Cancelling twice delivered a second completion");

            yield return null;
        }

        [UnityTest, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public IEnumerator RemoteSession_CancellingACompletedProcess_DoesNotRegisterAPoller()
        {
            Assert.IsFalse(SetupFailed, "Failed to setup game");

            // Given: a session that has already been cancelled, so its process is gone and the
            // poller service has been unregistered.
            Guid processGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response => { });
            Assert.AreNotEqual(Guid.Empty, processGuid, "No remote session process was started");

            LootLockerSDKManager.CancelRemoteSessionProcess(processGuid);

            // When: cancelling the stale guid again.
            LootLockerSDKManager.CancelRemoteSessionProcess(processGuid);

            // Then: no empty poller is left registered. A cancel that went through GetInstance()
            // would register a fresh service that has no processes and is never unregistered.
            Assert.IsFalse(LootLockerLifecycleManager.HasService<LootLockerAPIManager.RemoteSessionPoller>(),
                "Cancelling a completed process left an empty RemoteSessionPoller registered");

            yield return null;
        }

        [UnityTest, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public IEnumerator RemoteSession_StartingANewSessionDoesNotCompleteTheOldOneLater()
        {
            Assert.IsFalse(SetupFailed, "Failed to setup game");

            // Given: a first session that is cancelled, then a second one started immediately.
            var firstSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            Guid firstProcessGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response => firstSessionCompletions.Add(response.lease_status));
            Assert.AreNotEqual(Guid.Empty, firstProcessGuid, "No remote session process was started");

            LootLockerSDKManager.CancelRemoteSessionProcess(firstProcessGuid);
            Assert.AreEqual(1, firstSessionCompletions.Count, "Cancelling did not deliver a completion synchronously");

            var secondSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            Guid secondProcessGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response => secondSessionCompletions.Add(response.lease_status));
            Assert.AreNotEqual(Guid.Empty, secondProcessGuid, "No second remote session process was started");
            Assert.AreNotEqual(firstProcessGuid, secondProcessGuid, "The second session reused the first process");

            // When: let a couple of frames pass, which is where a deferred cancellation would fire.
            yield return null;
            yield return null;

            // Then: the first session's cancellation never reaches the second session's callback.
            Assert.AreEqual(1, firstSessionCompletions.Count, "The first session was completed more than once");
            Assert.IsFalse(secondSessionCompletions.Contains(LootLockerRemoteSessionLeaseStatus.Cancelled),
                "The first session's cancellation was delivered to the second session's callback");

            LootLockerSDKManager.CancelRemoteSessionProcess(secondProcessGuid);
        }

        [UnityTest, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public IEnumerator RemoteSession_StartingANewSessionSupersedesTheOldOneSynchronously()
        {
            Assert.IsFalse(SetupFailed, "Failed to setup game");

            // Given
            var firstSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            Guid firstProcessGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response => firstSessionCompletions.Add(response.lease_status));
            Assert.AreNotEqual(Guid.Empty, firstProcessGuid, "No remote session process was started");

            // When: starting a second session supersedes the first.
            var secondSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            Guid secondProcessGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response => secondSessionCompletions.Add(response.lease_status));

            // Then: the superseded session is notified before the new one is registered.
            Assert.AreEqual(1, firstSessionCompletions.Count, "Superseding did not notify the old session synchronously");
            Assert.AreEqual(LootLockerRemoteSessionLeaseStatus.Cancelled, firstSessionCompletions[0]);
            Assert.AreEqual(0, secondSessionCompletions.Count, "The new session was completed by the supersede");

            LootLockerSDKManager.CancelRemoteSessionProcess(secondProcessGuid);
            yield return null;
        }

        [UnityTest, Category("LootLocker"), Category("LootLockerCI"), Category("LootLockerCIFast")]
        public IEnumerator RemoteSession_SupersededCallbackStartingASession_LeavesOnlyTheNewestProcess()
        {
            Assert.IsFalse(SetupFailed, "Failed to setup game");

            // Given: a first session whose completion callback starts a replacement session.
            var firstSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            var nestedSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            Guid nestedProcessGuid = Guid.Empty;
            Guid firstProcessGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response =>
                {
                    firstSessionCompletions.Add(response.lease_status);
                    nestedProcessGuid = LootLockerSDKManager.StartRemoteSession(
                        leaseResponse => { },
                        updateResponse => { },
                        nestedResponse => nestedSessionCompletions.Add(nestedResponse.lease_status));
                });
            Assert.AreNotEqual(Guid.Empty, firstProcessGuid, "No remote session process was started");

            // When: a second session supersedes the first, whose callback starts a third.
            var secondSessionCompletions = new List<LootLockerRemoteSessionLeaseStatus>();
            Guid secondProcessGuid = LootLockerSDKManager.StartRemoteSession(
                response => { },
                response => { },
                response => secondSessionCompletions.Add(response.lease_status));

            // Then: the nested start superseded the second session, so only the nested one survives.
            Assert.AreEqual(1, firstSessionCompletions.Count, "The first session was not completed exactly once");
            Assert.AreEqual(LootLockerRemoteSessionLeaseStatus.Cancelled, firstSessionCompletions[0]);
            Assert.AreNotEqual(Guid.Empty, nestedProcessGuid, "The nested session was not started");
            Assert.AreEqual(1, secondSessionCompletions.Count, "The second session was not superseded by the nested start");
            Assert.AreEqual(LootLockerRemoteSessionLeaseStatus.Cancelled, secondSessionCompletions[0]);
            Assert.AreEqual(0, nestedSessionCompletions.Count, "The nested session was completed by the supersede");

            // And the nested session is the only one still running.
            LootLockerSDKManager.CancelRemoteSessionProcess(nestedProcessGuid);
            Assert.AreEqual(1, nestedSessionCompletions.Count, "The nested session was not the surviving process");

            LootLockerSDKManager.CancelRemoteSessionProcess(secondProcessGuid);
            Assert.AreEqual(1, secondSessionCompletions.Count, "Cancelling the superseded session completed it again");

            yield return null;
        }
    }
}
