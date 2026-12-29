import { useCallback, useEffect, useState } from 'react';
import { changeStatus, createTicket, getStats, getTickets } from './api';
import type { NewTicket, Stats, Status, Ticket } from './api';
import { TicketForm } from './TicketForm';
import { TicketRow } from './TicketRow';

export function App() {
  const [tickets, setTickets] = useState<Ticket[]>([]);
  const [stats, setStats] = useState<Stats | null>(null);
  const [filter, setFilter] = useState<Status | ''>('');
  const [error, setError] = useState('');

  const reload = useCallback(async () => {
    const [newTickets, newStats] = await Promise.all([getTickets(filter), getStats()]);
    setTickets(newTickets);
    setStats(newStats);
  }, [filter]);

  // Runs an action, refreshes the page data and shows a message if something fails.
  // Returns true when it worked, so the form knows whether it may clear itself.
  const run = useCallback(
    async (action?: () => Promise<unknown>) => {
      try {
        setError('');
        await action?.();
        await reload();
        return true;
      } catch (problem) {
        setError(problem instanceof Error ? problem.message : 'Something went wrong.');
        return false;
      }
    },
    [reload],
  );

  // Load on the first render and again whenever the filter changes.
  useEffect(() => {
    void run();
  }, [run]);

  return (
    <main>
      <h1>Support Desk</h1>

      {stats && (
        <p className="stats">
          {stats.open} open · {stats.inProgress} in progress · {stats.resolved} resolved
          {stats.averageHoursToResolve !== null && ` · ${stats.averageHoursToResolve} h on average`}
        </p>
      )}

      {error && <p className="error" role="alert">{error}</p>}

      <TicketForm onCreate={(ticket: NewTicket) => run(() => createTicket(ticket))} />

      <label className="filter">
        Show
        <select value={filter} onChange={(event) => setFilter(event.target.value as Status | '')}>
          <option value="">All tickets</option>
          <option value="Open">Open</option>
          <option value="InProgress">In progress</option>
          <option value="Resolved">Resolved</option>
        </select>
      </label>

      <ul className="tickets">
        {tickets.map((ticket) => (
          <TicketRow
            key={ticket.id}
            ticket={ticket}
            onMove={(status) => run(() => changeStatus(ticket.id, status))}
          />
        ))}
      </ul>
      {tickets.length === 0 && <p>No tickets here.</p>}
    </main>
  );
}
