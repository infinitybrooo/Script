// Misma regla que app/Core/DistinctLabels.cs: un correo no sirve de nombre y los homónimos llevan el final de su ID.
export const safeLabel = value => !value || /^[^\s@]+@[\p{L}\p{N}-]+(?:\.[\p{L}\p{N}-]+)+$/u.test(value) ? '' : value;

export function idSuffixes(ids) {
  const values = ids.map(safeLabel);
  const result = new Array(ids.length);
  let pending = values.map((_, index) => index);
  for (let length = 4; pending.length; length++) {
    for (const i of pending) result[i] = values[i] === '' ? '#' + (i + 1) : '…' + values[i].slice(Math.max(0, values[i].length - length));
    pending = pending.filter(i => values[i].length > length && pending.filter(j => result[j] === result[i]).length > 1);
  }
  return result;
}

export function distinctLabels(rows) {
  const names = rows.map(row => safeLabel(row.name));
  const used = new Set(), pending = [];
  const claim = value => !used.has(value) && Boolean(used.add(value));
  const groupBy = (indexes, key) => {
    const groups = new Map();
    for (const i of indexes) groups.set(key(i), [...(groups.get(key(i)) || []), i]);
    return groups;
  };
  for (const [name, indexes] of groupBy(names.keys(), i => names[i])) {
    if (indexes.length === 1 && name !== '') used.add(name);
    else pending.push(...indexes);
  }
  for (const i of pending) if (names[i] === '') names[i] = 'Sin nombre';
  const duplicates = [];
  for (const indexes of groupBy(pending, i => names[i]).values()) {
    if (indexes.length > 1 || !claim(names[indexes[0]])) duplicates.push(...indexes);
  }
  const suffixes = idSuffixes(duplicates.map(i => rows[i].id));
  duplicates.forEach((i, j) => {
    const basis = names[i] + ' · cuenta ' + suffixes[j];
    let candidate = basis;
    for (let number = 2; !claim(candidate); number++) candidate = basis + ' (' + number + ')';
    names[i] = candidate;
  });
  return names;
}

// Equipo de editores con nombres distinguibles; las cuentas guardadas que ya no están en el equipo siguen en la lista.
export function editorChoices(team, saved, known = new Map()) {
  const people = [...new Map(team.map(person => [person.sub, person])).values()];
  const missing = saved.filter(sub => !people.some(person => person.sub === sub));
  const unknown = missing.filter(sub => !known.get(sub));
  const suffixes = idSuffixes(unknown);
  const all = [...people.map(person => ({ id: person.sub, name: person.name })),
    ...missing.map(sub => ({ id: sub, name: known.get(sub) ? known.get(sub) + ' · ya no es editor' : 'Cuenta no disponible ' + suffixes[unknown.indexOf(sub)] }))];
  const labels = distinctLabels(all);
  return all.map((person, i) => [person.id, labels[i]]);
}

export function listNames(names) {
  return names.length === 1 ? names[0] : names.slice(0, -1).join(', ') + ' y ' + names.at(-1);
}
