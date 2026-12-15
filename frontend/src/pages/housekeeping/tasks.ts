import { request } from '../../services/http'
import type { Page } from '../../services/types'

export interface Task {
  id: string
  roomId: string
  roomNumber: string
  status: 'PENDIENTE' | 'EN_LIMPIEZA' | 'COMPLETADA'
  startedAt: string | null
  completedAt: string | null
  nextArrival: string | null
  version: number
}

export const states = { PENDIENTE: 'Pendiente', EN_LIMPIEZA: 'En proceso', COMPLETADA: 'Completada' }
export const taskPage = (page: number) => request<Page<Task>>('/housekeeping/tasks?page='+page+'&pageSize=20')

export async function allTasks() {
  const first = await taskPage(1)
  const tasks = [...first.items]
  for (let page = 2; page <= Math.ceil(first.total/first.pageSize); page++) {
    const next = await taskPage(page)
    if (next.page !== page || next.total !== first.total || next.pageSize !== first.pageSize)
      throw new Error('La asignación cambió durante la consulta. Vuelve a cargar tus tareas.')
    tasks.push(...next.items)
  }
  if (tasks.length !== first.total || new Set(tasks.map(t=>t.id)).size !== first.total)
    throw new Error('La lista de tareas cambió. Vuelve a cargarla.')
  return { tasks, pageSize: first.pageSize }
}

export function transition(task:Task) {
  if (task.status === 'PENDIENTE') return { action:'start', label:'En proceso', question:'¿Iniciar esta limpieza?' }
  if (task.status === 'EN_LIMPIEZA') return { action:'complete', label:'Completada', question:'¿Confirmas que terminaste esta limpieza?' }
  return null
}
