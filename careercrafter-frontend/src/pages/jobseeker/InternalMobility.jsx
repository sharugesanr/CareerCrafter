import { useState, useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import api from '../../services/api'

export default function InternalMobility() {
  const navigate = useNavigate()
  const [jobs, setJobs] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(null)

  useEffect(() => {
    api.get('/jobs/internal-mobility')
      .then(res => setJobs(res.data))
      .catch(err => {
        setError(err.response?.data?.message ||
          'Internal Mobility is available to internal employees only. Update your profile if this is a mistake.')
      })
      .finally(() => setLoading(false))
  }, [])

  if (loading) return <div className="text-center py-5"><div className="spinner-border text-primary" /></div>

  return (
    <div>
      <h4 className="mb-1">Internal Mobility</h4>
      <p className="text-muted mb-4">Open roles at your own organization, scored against your skill profile.</p>

      {error && (
        <div className="alert alert-warning">
          {error} <a href="/jobseeker/profile">Go to Profile</a>
        </div>
      )}

      {!error && jobs.length === 0 ? (
        <div className="text-center text-muted py-5">
          <p>No internal openings right now.</p>
          <small>Check back later, or update your profile with skills to improve matches.</small>
        </div>
      ) : (
        jobs.map(job => (
          <div key={job.jobId} className="card mb-3 shadow-sm">
            <div className="card-body d-flex justify-content-between align-items-start">
              <div>
                <h5 className="mb-1">{job.title}</h5>
                <p className="text-muted mb-1">{job.companyName} — {job.location}</p>
                {job.matchScore != null && (
                  <span className="badge bg-success me-2">{Math.round(job.matchScore)}% match</span>
                )}
                <span className="badge bg-primary me-2">Internal</span>
                <span className="badge bg-secondary me-2">{job.jobType}</span>
                <span className="badge bg-light text-dark border">{job.salaryRange}</span>
              </div>
              <button className="btn btn-outline-primary btn-sm"
                onClick={() => navigate(`/jobseeker/jobs/${job.jobId}`)}>
                View Details
              </button>
            </div>
          </div>
        ))
      )}
    </div>
  )
}
