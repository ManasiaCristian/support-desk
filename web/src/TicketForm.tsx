import { useState } from 'react';
import type { FormEvent } from 'react';
import type { NewTicket, Priority } from './api';

const empty: NewTicket = { title: '', description: '', customerEmail: '', priority: 'Normal' };

export function TicketForm({ onCreate }: { onCreate: (ticket: NewTicket) => Promise<boolean> }) {
  const [ticket, setTicket] = useState(empty);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (await onCreate(ticket)) setTicket(empty);
  }

  return (
    <form onSubmit={submit}>
      <label>
        Title
        <input
          required
          minLength={3}
          maxLength={120}
          value={ticket.title}
          onChange={(event) => setTicket({ ...ticket, title: event.target.value })}
        />
      </label>
      <label>
        Customer email
        <input
          required
          type="email"
          value={ticket.customerEmail}
          onChange={(event) => setTicket({ ...ticket, customerEmail: event.target.value })}
        />
      </label>
      <label>
        Priority
        <select
          value={ticket.priority}
          onChange={(event) => setTicket({ ...ticket, priority: event.target.value as Priority })}
        >
          <option>Low</option>
          <option>Normal</option>
          <option>High</option>
        </select>
      </label>
      <label className="wide">
        Description
        <textarea
          required
          maxLength={2000}
          value={ticket.description}
          onChange={(event) => setTicket({ ...ticket, description: event.target.value })}
        />
      </label>
      <button>Create ticket</button>
    </form>
  );
}
