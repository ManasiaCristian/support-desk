import type { Status, Ticket } from './api';

// The next step offered for each status. The server checks the same rules again.
const nextStep: Record<Status, { status: Status; label: string }> = {
  Open: { status: 'InProgress', label: 'Start' },
  InProgress: { status: 'Resolved', label: 'Resolve' },
  Resolved: { status: 'InProgress', label: 'Reopen' },
};

const statusName: Record<Status, string> = {
  Open: 'Open',
  InProgress: 'In progress',
  Resolved: 'Resolved',
};

export function TicketRow({ ticket, onMove }: { ticket: Ticket; onMove: (status: Status) => void }) {
  const next = nextStep[ticket.status];

  return (
    <li>
      <div>
        <strong>{ticket.title}</strong>
        <p>{ticket.description}</p>
        <small>
          #{ticket.id} · {ticket.customerEmail} · {ticket.priority} priority · {statusName[ticket.status]}
        </small>
      </div>
      <button onClick={() => onMove(next.status)}>{next.label}</button>
    </li>
  );
}
