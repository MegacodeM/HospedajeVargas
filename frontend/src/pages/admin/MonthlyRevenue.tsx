import { useState } from 'react'
import { useResource } from '../../components/useResource'
import { Failure, Loading } from '../../components/Feedback'
import { admin } from './api'
import { nextDay } from '../receptionist/dates'

const monthName = new Intl.DateTimeFormat('es-PE',{month:'short',timeZone:'UTC'})
const money = new Intl.NumberFormat('es-PE',{minimumFractionDigits:2,maximumFractionDigits:2})
async function revenueByMonth(day:string, count:number) {
  const anchor = new Date(day.slice(0,7)+'-01T00:00:00Z')
  return Promise.all(Array.from({length:count},async (_,i) => {
    const start = new Date(Date.UTC(anchor.getUTCFullYear(),anchor.getUTCMonth()+i-count+1,1))
    const end = new Date(Date.UTC(start.getUTCFullYear(),start.getUTCMonth()+1,1))
    const from = start.toISOString().slice(0,10)
    const to = i===count-1 ? nextDay(day) : end.toISOString().slice(0,10)
    const report = await admin.revenue(from,to)
    return {month:from.slice(0,7),label:monthName.format(start),value:Number(report.net),net:report.net}
  }))
}

export function MonthlyRevenue({ day }: { day:string }) {
  const [count,setCount] = useState(6)
  const report = useResource(() => revenueByMonth(day,count),[day,count])
  const months = report.data ?? []
  const high = Math.max(0,...months.map(m => m.value))
  const low = Math.min(0,...months.map(m => m.value))
  const range = high-low || 1
  const scaleY = (value:number) => 16+(high-value)*132/range
  const baseline = high===0 && low===0 ? 148 : scaleY(0)
  const width = 490/count
  return <section className="rx-panel ad-months"><header><h2>Ingresos mensuales</h2>
    <select aria-label="Periodo de ingresos mensuales" value={count} onChange={e=>setCount(Number(e.target.value))}><option value={3}>Últimos 3 meses</option><option value={6}>Últimos 6 meses</option></select>
  </header>
  {report.loading ? <Loading /> : report.error ? <Failure message={report.error} retry={report.retry} /> : <>
    <svg className="ad-bars" viewBox="0 0 590 180" role="img" aria-label="Ingresos netos simulados en soles por mes. Valores exactos en el detalle mensual.">
      <defs><linearGradient id="ad-bar-color" x2="0" y2="1"><stop stopColor="#a32c58"/><stop offset="1" stopColor="#dca8bc"/></linearGradient></defs>
      {(high===low ? [0] : [high,(high+low)/2,low]).map(t=><g key={t}><line x1="89" x2="582" y1={high===low?148:scaleY(t)} y2={high===low?148:scaleY(t)} stroke="#e1dce3"/><text x="82" textAnchor="end" y={(high===low?148:scaleY(t))+4}>S/ {money.format(t)}</text></g>)}
      <line x1="89" x2="582" y1={baseline} y2={baseline} stroke="#9691a1"/>
      {months.map((m,i)=>{const x=91+i*width;const top=scaleY(m.value);return <g key={m.month}><title>{m.month} · S/ {m.net}</title>
        {m.value!==0 && <rect x={x+width*.15} y={Math.min(top,baseline)} width={width*.7} height={Math.abs(top-baseline)} rx="4" fill="url(#ad-bar-color)"/>}
        <text x={x+width/2} y="170" textAnchor="middle">{m.label}</text>
      </g>})}
    </svg>
    <details className="ad-month-values"><summary>Detalle mensual · neto simulado en PEN</summary><dl>{months.map(m=><div key={m.month}><dt>{m.month}</dt><dd>S/ {m.net}</dd></div>)}</dl></details>
  </>}
  </section>
}
