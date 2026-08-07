import { useState, useEffect } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import api from '../../services/api'

export default function LearningRecommendations() {
  const { jobId } = useParams()
  const navigate = useNavigate()
  const [result, setResult] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)

  useEffect(() => {
    api.get(`/learning/recommendations/${jobId}`)
      .then(res => setResult(res.data))
      .catch(err => setError(err.response?.data?.message || 'Failed to load learning recommendations.'))
      .finally(() => setLoading(false))
  }, [jobId])

  const handleDismiss = async (recommendationId) => {
    try {
      await api.patch(`/learning/recommendations/${recommendationId}/dismiss`)
      setResult({
        ...result,
        recommendations: result.recommendations.filter(r => r.learningRecommendationId !== recommendationId)
      })
    } catch (err) {
      console.error(err)
    }
  }

  if (loading) return <div className="text-center py-5"><div className="spinner-border text-primary" /></div>

  return (
    <div>
      <button className="btn btn-link ps-0 mb-3" onClick={() => navigate(-1)}>← Back</button>
      <h4 className="mb-1">Learning Recommendations</h4>
      <p className="text-muted mb-4">A suggested learning path to close your skill gap for this role.</p>

      {error && <div className="alert alert-danger">{error}</div>}

      {result && (
        <>
          {result.missingSkills?.length > 0 && (
            <div className="mb-3">
              <strong className="me-2">Skills to build:</strong>
              {result.missingSkills.map(skill => (
                <span key={skill} className="badge bg-warning text-dark me-1">{skill}</span>
              ))}
            </div>
          )}

          {result.message && (
            <div className="alert alert-info">{result.message}</div>
          )}

          {result.recommendations?.length === 0 && !result.message && (
            <div className="text-center text-muted py-4">No recommendations to show.</div>
          )}

          {result.recommendations?.filter(r => !r.isDismissed).map(rec => (
            <div key={rec.learningRecommendationId} className="card mb-3 shadow-sm">
              <div className="card-body">
                <div className="d-flex justify-content-between align-items-start">
                  <div>
                    <h6 className="mb-1">{rec.resource.title}</h6>
                    <p className="text-muted small mb-2">
                      {rec.resource.provider} {rec.resource.resourceType ? `· ${rec.resource.resourceType}` : ''}
                      {rec.resource.skillName && <span className="badge bg-light text-dark border ms-2">{rec.resource.skillName}</span>}
                    </p>
                  </div>
                  <button className="btn btn-outline-secondary btn-sm"
                    onClick={() => handleDismiss(rec.learningRecommendationId)}>
                    Dismiss
                  </button>
                </div>
                {rec.rationale && <p className="small mb-2">{rec.rationale}</p>}
                <a href={rec.resource.url} target="_blank" rel="noreferrer" className="btn btn-primary btn-sm">
                  Open Resource
                </a>
              </div>
            </div>
          ))}
        </>
      )}
    </div>
  )
}
