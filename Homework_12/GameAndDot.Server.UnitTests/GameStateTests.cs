using DotAndGame.Shared;
using GameAndDot.Server;

namespace GameAndDot.Server.UnitTests
{
    [TestClass]
    public sealed class GameStateTests
    {
        [TestMethod]
        public void AddPlayer_FirstPlayer_AssignsRedColor()
        {
            var state = new GameState();
            var player = CreatePlayer("alex-id", "Alex");

            bool added = state.TryAddPlayer(player, out string? rejectionReason);

            Assert.IsTrue(added);
            Assert.IsNull(rejectionReason);
            Assert.AreEqual("#E74C3C", player.Color);
        }

        [TestMethod]
        public void AddPlayer_TwoPlayers_AssignsDifferentColors()
        {
            var state = new GameState();
            var firstPlayer = CreatePlayer("alex-id", "Alex");
            var secondPlayer = CreatePlayer("maria-id", "Maria");

            bool firstAdded = state.TryAddPlayer(firstPlayer, out string? firstError);
            bool secondAdded = state.TryAddPlayer(secondPlayer, out string? secondError);

            Assert.IsTrue(firstAdded);
            Assert.IsNull(firstError);
            Assert.IsTrue(secondAdded);
            Assert.IsNull(secondError);
            Assert.AreEqual("#E74C3C", firstPlayer.Color);
            Assert.AreEqual("#3498DB", secondPlayer.Color);
            Assert.AreNotEqual(firstPlayer.Color, secondPlayer.Color);
        }

        [TestMethod]
        public void PlacePoint_StoresPlayersColor()
        {
            var state = new GameState();
            var player = AddPlayer(state, "alex-id", "Alex");

            GamePoint? point = state.TryPlacePoint(player.Id, 0.25f, 0.40f);

            Assert.IsNotNull(point);
            Assert.AreEqual(player.Color, point.Color);
        }

        [TestMethod]
        public void PlacePoint_UsesPlayerFromConnectionId()
        {
            var state = new GameState();
            var player = AddPlayer(state, "maria-connection", "Maria");

            GamePoint? point = state.TryPlacePoint("maria-connection", 0.5f, 0.5f);

            Assert.IsNotNull(point);
            Assert.AreEqual(player.Id, point.PlayerId);
        }

        [TestMethod]
        public void RemovePlayer_WithAnotherPlayerConnected_KeepsPointsAndRemovesPlayer()
        {
            var state = new GameState();
            var alex = AddPlayer(state, "alex-id", "Alex");
            var maria = AddPlayer(state, "maria-id", "Maria");

            state.TryPlacePoint(alex.Id, 0.2f, 0.3f);
            state.TryPlacePoint(maria.Id, 0.7f, 0.8f);

            bool removed = state.RemovePlayer(alex.Id);
            var snapshot = state.GetSnapshot();

            Assert.IsTrue(removed);
            Assert.HasCount(1, snapshot.Players);
            Assert.AreEqual("Maria", snapshot.Players[0].Name);
            Assert.HasCount(2, snapshot.Points);

            GamePoint alexPoint = snapshot.Points.First(p => p.PlayerId == alex.Id);
            Assert.AreEqual(alex.Color, alexPoint.Color);
        }

        [TestMethod]
        public void AddPlayer_AfterAnotherPlayerLeaves_GetsSnapshotWithOldPoints()
        {
            var state = new GameState();
            var alex = AddPlayer(state, "alex-id", "Alex");
            AddPlayer(state, "maria-id", "Maria");

            state.TryPlacePoint(alex.Id, 0.25f, 0.40f);
            state.RemovePlayer(alex.Id);

            AddPlayer(state, "ivan-id", "Ivan");
            var snapshot = state.GetSnapshot();

            Assert.HasCount(2, snapshot.Players);
            Assert.HasCount(1, snapshot.Points);
            Assert.AreEqual(alex.Id, snapshot.Points[0].PlayerId);
            Assert.AreEqual(alex.Color, snapshot.Points[0].Color);
        }

        [TestMethod]
        public void RemoveLastPlayer_ClearsPoints()
        {
            var state = new GameState();
            var player = AddPlayer(state, "alex-id", "Alex");
            state.TryPlacePoint(player.Id, 0.25f, 0.40f);

            bool removed = state.RemovePlayer(player.Id);
            var snapshot = state.GetSnapshot();

            Assert.IsTrue(removed);
            Assert.IsEmpty(snapshot.Players);
            Assert.IsEmpty(snapshot.Points);
        }

        [TestMethod]
        public void AddPlayer_AfterLastPlayerLeaves_StartsEmptySessionAndResetsColors()
        {
            var state = new GameState();
            var firstPlayer = AddPlayer(state, "alex-id", "Alex");
            state.TryPlacePoint(firstPlayer.Id, 0.25f, 0.40f);
            state.RemovePlayer(firstPlayer.Id);

            var nextPlayer = CreatePlayer("ivan-id", "Ivan");
            bool added = state.TryAddPlayer(nextPlayer, out string? rejectionReason);
            var snapshot = state.GetSnapshot();

            Assert.IsTrue(added);
            Assert.IsNull(rejectionReason);
            Assert.AreEqual("#E74C3C", nextPlayer.Color);
            Assert.HasCount(1, snapshot.Players);
            Assert.IsEmpty(snapshot.Points);
        }

        [TestMethod]
        public void AddPlayer_WhenPaletteIsFull_RejectsNextPlayer()
        {
            var state = new GameState();

            for (int i = 0; i < 6; i++)
            {
                var player = CreatePlayer($"player-{i}", $"Player {i}");
                bool added = state.TryAddPlayer(player, out string? rejectionReason);

                Assert.IsTrue(added);
                Assert.IsNull(rejectionReason);
            }

            var seventhPlayer = CreatePlayer("player-6", "Player 6");
            bool seventhAdded = state.TryAddPlayer(seventhPlayer, out string? error);
            var snapshot = state.GetSnapshot();

            Assert.IsFalse(seventhAdded);
            Assert.IsNotNull(error);
            Assert.HasCount(6, snapshot.Players);
        }

        [TestMethod]
        public void PlacePoint_InvalidCoordinates_DoesNotAddPoint()
        {
            var state = new GameState();
            var player = AddPlayer(state, "alex-id", "Alex");

            Assert.IsNull(state.TryPlacePoint(player.Id, -0.1f, 0.5f));
            Assert.IsNull(state.TryPlacePoint(player.Id, 1.1f, 0.5f));
            Assert.IsNull(state.TryPlacePoint(player.Id, float.NaN, 0.5f));
            Assert.IsNull(state.TryPlacePoint(player.Id, 0.5f, float.PositiveInfinity));
            Assert.IsEmpty(state.GetSnapshot().Points);
        }

        [TestMethod]
        public void PlacePoint_UnknownConnection_DoesNotAddPoint()
        {
            var state = new GameState();

            GamePoint? point = state.TryPlacePoint("unknown-connection", 0.5f, 0.5f);

            Assert.IsNull(point);
            Assert.IsEmpty(state.GetSnapshot().Points);
        }

        [TestMethod]
        public void NewGameState_HasNoPlayersOrPoints()
        {
            var state = new GameState();
            var snapshot = state.GetSnapshot();

            Assert.IsEmpty(snapshot.Players);
            Assert.IsEmpty(snapshot.Points);
        }

        private static Player CreatePlayer(string id, string name)
        {
            return new Player
            {
                Id = id,
                Name = name
            };
        }

        private static Player AddPlayer(GameState state, string id, string name)
        {
            var player = CreatePlayer(id, name);
            bool added = state.TryAddPlayer(player, out string? rejectionReason);

            Assert.IsTrue(added);
            Assert.IsNull(rejectionReason);

            return player;
        }
    }
}
