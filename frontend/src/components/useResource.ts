import { useCallback, useEffect, useState } from 'react'
export function useResource<T>(load: () => Promise<T>, dependencies: readonly unknown[] = []) {
  const [data, setData] = useState<T | null>(null); const [error, setError] = useState(''); const [loading, setLoading] = useState(true); const [attempt, setAttempt] = useState(0)
  useEffect(() => { let current = true; setLoading(true); setError(''); load().then(value => { if (current) setData(value) }).catch(e => { if (current) { setData(null); setError(e instanceof Error ? e.message : 'No se pudo cargar la información.') } }).finally(() => { if (current) setLoading(false) }); return () => { current = false } }, [...dependencies, attempt])
  return { data, error, loading, retry: useCallback(() => setAttempt(a => a + 1), []) }
}
