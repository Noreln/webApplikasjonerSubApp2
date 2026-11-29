
import { useState } from "react";
import type { FormEvent } from "react";

import SearchForm from "./components/SearchForm";
import RoomCard from "./components/RoomCard";

import { searchRooms, deleteRoom, createRoom, updateRoom } from "./services/api";

import type { NewRoom, RoomSearch } from "./services/api";
import type { Room } from "./types/Room";

import "./App.css";

function App() {
  const [rooms, setRooms] = useState<Room[]>([]);
  const [hasSearched, setHasSearched] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [deletingRoomId, setDeletingRoomId] = useState<number | null>(null);
  const [showCreateForm, setShowCreateForm] = useState(false);
  const [newRoom, setNewRoom] = useState<NewRoom>({
    name: "",
    capacity: 1,
    location: "",
    description: "",
  });
  const [successMessage, setSuccessMessage] = useState("");
  const [editingRoom, setEditingRoom] = useState<Room | null>(null);
  const [editRoomData, setEditRoomData] = useState<NewRoom>({
    name: "",
    capacity: 1,
    location: "",
    description: "",
  });

  async function handleSearch(search: RoomSearch) {
    setLoading(true);
    setError("");
    setHasSearched(true);

    try {
      const availableRooms = await searchRooms(search);
      setRooms(availableRooms);
    } catch (err) {
      setRooms([]);
      setError(
        err instanceof Error
          ? err.message
          : "Something went wrong."
      );
    } finally {
      setLoading(false);
    }
  }

  function handleBook(room: Room) {
    const params = new URLSearchParams({
      roomId: room.id.toString(),
    });

    window.location.href = `/booking?${params.toString()}`;
  }


  async function handleDelete(room: Room) {
    const confirmed = window.confirm(
      `Are you sure you want to delete ${room.name}?`
    );

    if (!confirmed) {
      return;
    }

    setDeletingRoomId(room.id);
    setError("");

    try {
      await deleteRoom(room.id);

      setRooms((currentRooms) =>
        currentRooms.filter((r) => r.id !== room.id)
      );
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "Could not delete room."
      );
    } finally {
      setDeletingRoomId(null);
    }
  }

  async function handleCreateRoom(
    event: FormEvent<HTMLFormElement>
  ) {
    event.preventDefault();

    setError("");
    setSuccessMessage("");

    try {
      await createRoom(newRoom);

      setSuccessMessage("Room created successfully!");

      setNewRoom({
        name: "",
        capacity: 1,
        location: "",
        description: "",
      });

      setShowCreateForm(false);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "Could not create room."
      );
    }
  }

  function handleEdit(room: Room) {
    setEditingRoom(room);

    setEditRoomData({
      name: room.name,
      capacity: room.capacity,
      location: room.location,
      description: room.description ?? "",
    });

    setError("");
    setSuccessMessage("");
  }

  async function handleUpdateRoom(
    event: FormEvent<HTMLFormElement>
  ) {
    event.preventDefault();

    if (!editingRoom) return;

    setError("");
    setSuccessMessage("");

    try {
      await updateRoom(
        editingRoom.id,
        editRoomData
      );

      setRooms((currentRooms) =>
        currentRooms.map((room) =>
          room.id === editingRoom.id
            ? { ...room, ...editRoomData }
            : room
        )
      );

      setEditingRoom(null);
      setSuccessMessage("Room updated successfully!");
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "Could not update room."
      );
    }
  }

  return (
    <>
      <header className="navbar">
        <div className="container navbar-content">
          <a href="/" className="brand">
            StudyRoom Booking
          </a>

          <nav>
            <a href="/">Home</a>
            <a href="/my-bookings">My Bookings</a>
            <a href="/rooms">Rooms</a>
            <a href="/equipment">Equipment</a>
          </nav>
        </div>
      </header>


      <main>
        {editingRoom && (
          <section className="edit-room-section">
            <div className="container">
              <form
                onSubmit={handleUpdateRoom}
                className="edit-room-form"
              >
                <h2>Edit room: {editingRoom.name}</h2>

                <label>Room name</label>
                <input
                  type="text"
                  required
                  value={editRoomData.name}
                  onChange={(e) =>
                    setEditRoomData({
                      ...editRoomData,
                      name: e.target.value,
                    })
                  }
                />

                <label>Location</label>
                <input
                  type="text"
                  required
                  value={editRoomData.location}
                  onChange={(e) =>
                    setEditRoomData({
                      ...editRoomData,
                      location: e.target.value,
                    })
                  }
                />

                <label>Capacity</label>
                <input
                  type="number"
                  min="1"
                  max="12"
                  required
                  value={editRoomData.capacity}
                  onChange={(e) =>
                    setEditRoomData({
                      ...editRoomData,
                      capacity: Number(e.target.value),
                    })
                  }
                />

                <label>Description</label>
                <textarea
                  value={editRoomData.description}
                  onChange={(e) =>
                    setEditRoomData({
                      ...editRoomData,
                      description: e.target.value,
                    })
                  }
                />

                <button type="submit">
                  Save changes
                </button>

                <button
                  type="button"
                  onClick={() => setEditingRoom(null)}
                >
                  Cancel
                </button>
              </form>
            </div>
          </section>
        )}

        {/* search form */}
        <SearchForm
          onSearch={handleSearch}
          loading={loading}
        />

        {/* available rooms section */}
        <section className="available-rooms">
          <div className="container">
            <h2>Available rooms</h2>

            <p className="subtitle">
              {hasSearched
                ? "Rooms available for your selected time."
                : "Search to find rooms available for your study session."}
            </p>

            {loading && (
              <p>Searching for available rooms...</p>
            )}

            {error && (
              <p className="error-message">{error}</p>
            )}

            {!loading && !error && hasSearched && rooms.length === 0 && (
              <p className="empty-message">
                No rooms found for your selected time.
              </p>
            )}

            {!loading && rooms.length > 0 && (
              <div className="room-grid">
                {rooms.map((room) => (
                  <RoomCard
                    key={room.id}
                    room={room}
                    onBook={handleBook}
                    onDelete={handleDelete}
                    onEdit={handleEdit}
                    deletingRoomId={deletingRoomId}
                  />
                ))}
              </div>
            )}
          </div>
        </section>
        {/* Create room section */}
        <section className="create-room-section">
          <div className="container">
            <button
              onClick={() => setShowCreateForm(!showCreateForm)}
            >
              {showCreateForm ? "Cancel" : "Create new room"}
            </button>

            {showCreateForm && (
              <form onSubmit={handleCreateRoom} className="create-room-form">
                <h2>Create a new room</h2>

                <label>Room name</label>
                <input
                  type="text"
                  required
                  value={newRoom.name}
                  onChange={(e) =>
                    setNewRoom({ ...newRoom, name: e.target.value })
                  }
                />

                <label>Location</label>
                <input
                  type="text"
                  required
                  value={newRoom.location}
                  onChange={(e) =>
                    setNewRoom({ ...newRoom, location: e.target.value })
                  }
                />

                <label>Capacity</label>
                <input
                  type="number"
                  min="1"
                  max="12"
                  required
                  value={newRoom.capacity}
                  onChange={(e) =>
                    setNewRoom({
                      ...newRoom,
                      capacity: Number(e.target.value),
                    })
                  }
                />

                <label>Description</label>
                <textarea
                  value={newRoom.description}
                  onChange={(e) =>
                    setNewRoom({
                      ...newRoom,
                      description: e.target.value,
                    })
                  }
                />

                <button type="submit">Save room</button>
              </form>
            )}

            {successMessage && (
              <p className="success-message">{successMessage}</p>
            )}
          </div>
        </section>
      </main>


      <footer className="footer">
        <p>StudyRoom Booking</p>
      </footer>
    </>
  );
}

export default App;
