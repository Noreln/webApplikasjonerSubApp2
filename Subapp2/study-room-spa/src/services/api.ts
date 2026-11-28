
import type { Room } from "../types/Room";

const API_URL =
  import.meta.env.VITE_API_BASE_URL || "http://localhost:5006";

export interface RoomSearch {
  date: string;
  startTime: string;
  endTime: string;
  people: number;
}

export async function searchRooms(
  search: RoomSearch
): Promise<Room[]> {
  const params = new URLSearchParams({
    date: search.date,
    startTime: search.startTime,
    endTime: search.endTime,
    people: search.people.toString(),
  });

  const response = await fetch(
    `${API_URL}/api/rooms/available?${params.toString()}`
  );

  if (!response.ok) {
    throw new Error("Could not find available rooms.");
  }

  return response.json();
}

export async function deleteRoom(id: number): Promise<void> {
  const response = await fetch(`${API_URL}/api/rooms/${id}`, {
    method: "DELETE",
  });

  if (!response.ok) {
    const message = await response.text();
    throw new Error(message || "Could not delete room.");
  }
}

export interface NewRoom {
  name: string;
  capacity: number;
  location: string;
  description: string;
}

export async function createRoom(room: NewRoom): Promise<Room> {
  const response = await fetch(`${API_URL}/api/rooms`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify(room),
  });

  if (!response.ok) {
    const message = await response.text();
    throw new Error(message || "Could not create room.");
  }

  return response.json();
}

export async function updateRoom(
  id: number,
  room: NewRoom
): Promise<Room> {
  const response = await fetch(`${API_URL}/api/rooms/${id}`, {
    method: "PUT",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify(room),
  });

  if (!response.ok) {
    const message = await response.text();
    throw new Error(message || "Could not update room.");
  }

  return response.json();
}
