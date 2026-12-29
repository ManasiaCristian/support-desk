// Every call to the server goes through this file.

export type Priority = 'Low' | 'Normal' | 'High';
export type Status = 'Open' | 'InProgress' | 'Resolved';

export interface Ticket {
  id: number;
  title: string;
  description: string;
  customerEmail: string;
  priority: Priority;
  status: Status;
  createdAt: string;
}

export interface NewTicket {
  title: string;
  description: string;
  customerEmail: string;
  priority: Priority;
}

export interface Stats {
  open: number;
  inProgress: number;
  resolved: number;
  averageHoursToResolve: number | null;
}

async function send<T>(url: string, options?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    headers: { 'Content-Type': 'application/json' },
    ...options,
  });
  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    throw new Error(problem?.title ?? `The server answered ${response.status}.`);
  }
  return response.json();
}

export const getTickets = (status: Status | '') =>
  send<Ticket[]>(`/api/tickets${status ? `?status=${status}` : ''}`);

export const getStats = () => send<Stats>('/api/tickets/stats');

export const createTicket = (ticket: NewTicket) =>
  send<Ticket>('/api/tickets', { method: 'POST', body: JSON.stringify(ticket) });

export const changeStatus = (id: number, status: Status) =>
  send<Ticket>(`/api/tickets/${id}/status`, { method: 'PUT', body: JSON.stringify({ status }) });
