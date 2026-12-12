// The durable marker contains no contact details, body, quote token, or authentication material.
export function isUncertain(name: string) { try { return sessionStorage.getItem(`hv-intent:${name}`) === 'pending' } catch { return true } }
export function markUncertain(name: string) { sessionStorage.setItem(`hv-intent:${name}`, 'pending') }
export function clearUncertain(name: string) { try { sessionStorage.removeItem(`hv-intent:${name}`) } catch { /* Fail closed on the next visit. */ } }
