import { api } from '../../services/http'
import { useResource } from '../../components/useResource'
import { Failure, Loading } from '../../components/Feedback'
export default function Policy() {
  const data = useResource(api.website)
  return <section className="section container narrow"><p className="eyebrow"><span /> INFORMACIÓN PARA TU ESTADÍA</p><h1>Políticas y condiciones</h1><p className="lead">Consulta las condiciones publicadas por el hospedaje.</p>{data.loading ? <Loading /> : data.error ? <Failure message={data.error} retry={data.retry} /> : data.data?.policy ? <article className="policy-card"><h2>Condiciones de la estancia</h2><p>{data.data.policy.operationalText}</p><p>{data.data.policy.displayText}</p><small>Versión {data.data.policy.version}</small></article> : <div className="empty-state"><p>Las condiciones aún no están publicadas.</p></div>}</section>
}
