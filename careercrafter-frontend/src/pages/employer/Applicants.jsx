import { useState, useEffect } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import api from '../../services/api'
import useAutoDismissMessage from '../../hooks/useAutoDismissMessage'

const statusColors = {
  Applied: 'primary', Reviewed: 'info',
  Shortlisted: 'success', Hired: 'dark', Rejected: 'danger', Withdrawn: 'secondary'
}

/**
 * Enterprise Architecture Refactor, Phase 9 (items 3 & 5): this page previously only offered
 * Applied/Reviewed/Shortlisted/Rejected in the status dropdown even though the backend
 * (ApplicationService.UpdateApplicationStatusAsync) has fully supported "Hired" since Phase 5 —
 * setting it also triggers the internal-employee hiring flow (EmployeeOrganizationService.
 * CreateFromHireAsync). It also never surfaced the AI match score/explanation that ApplicantDto
 * already carries for every applicant, and had no way to see the fuller matched/missing-skills
 * breakdown (GET /applications/{id}/match-explanation, fetched lazily per-applicant on request
 * since it's heavier than the list view).
 */
export default function Applicants() {
  const { jobId } = useParams()
  const navigate = useNavigate()
  const [applicants, setApplicants] = useState([])
  const [loading, setLoading] = useState(true)
  const [message, setMessage] = useState(null)
  useAutoDismissMessage(message, setMessage)

  const [expandedMatchId, setExpandedMatchId] = useState(null)
  const [matchDetails, setMatchDetails] = useState({}) // applicationId -> MatchExplanationDto
  const [matchLoadingId, setMatchLoadingId] = useState(null)

  useEffect(() => {
    api.get(`/applications/job/${jobId}`)
      .then(res => setApplicants(res.data))
      .catch(err => console.error(err))
      .finally(() => setLoading(false))
  }, [jobId])

  const handleStatusChange = async (applicationId, newStatus) => {
    try {
      await api.patch(`/applications/${applicationId}/status`, { status: newStatus })
      setApplicants(applicants.map(a =>
        a.applicationId === applicationId ? { ...a, status: newStatus } : a
      ))
      setMessage({
        type: 'success',
        text: newStatus === 'Hired'
          ? `Marked as Hired. ${applicants.find(a => a.applicationId === applicationId)?.jobSeekerName || 'The candidate'} will now be eligible to request internal-employee status with your organization.`
          : `Status updated to ${newStatus}.`
      })
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to update.' })
    }
  }

  const handleDownloadResume = async (resumeId, fileName) => {
    try {
      const res = await api.get(`/resume/${resumeId}/download`, { responseType: 'blob' })
      const url = window.URL.createObjectURL(new Blob([res.data]))
      const link = document.createElement('a')
      link.href = url
      link.setAttribute('download', fileName)
      document.body.appendChild(link)
      link.click()
      link.remove()
    } catch (err) {
      setMessage({ type: 'danger', text: 'Failed to download resume.' })
    }
  }

  const toggleMatchDetails = async (applicationId) => {
    if (expandedMatchId === applicationId) {
      setExpandedMatchId(null)
      return
    }
    setExpandedMatchId(applicationId)
    if (matchDetails[applicationId]) return // already fetched

    setMatchLoadingId(applicationId)
    try {
      const res = await api.get(`/applications/${applicationId}/match-explanation`)
      setMatchDetails(prev => ({ ...prev, [applicationId]: res.data }))
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to load AI match details.' })
      setExpandedMatchId(null)
    } finally {
      setMatchLoadingId(null)
    }
  }

  if (loading) return <div className="text-center py-5"><div className="spinner-border text-primary" /></div>

  return (
    <div>
      <button className="btn btn-link ps-0 mb-3" onClick={() => navigate('/employer/listings')}>
        ← Back to Listings
      </button>
      <h4 className="mb-4">Applicants</h4>
      {message && <div className={`alert alert-${message.type}`}>{message.text}</div>}
      {applicants.length === 0 ? (
        <div className="text-center text-muted py-5">No applicants yet for this job.</div>
      ) : (
        applicants.map(app => (
          <div key={app.applicationId} className="card mb-3 shadow-sm">
            <div className="card-body">
              <div className="d-flex justify-content-between align-items-start">
                <div>
                  <h6 className="mb-1">{app.jobSeekerName}</h6>
                  <p className="text-muted small mb-1">{app.jobSeekerEmail}</p>
                  <span className={`badge bg-${statusColors[app.status] || 'secondary'} mb-2`}>
                    {app.status}
                  </span>
                  {app.matchScore != null && (
                    <span className="badge bg-success mb-2 ms-2">{Math.round(app.matchScore)}% AI match</span>
                  )}
                  {app.coverNote && <p className="small mb-1">Note: {app.coverNote}</p>}
                  <p className="text-muted small mb-0">
                    Applied: {new Date(app.appliedAt).toLocaleDateString()}
                  </p>

                  {app.matchExplanationSummary && (
                    <p className="small mb-1 mt-2"><strong>AI summary:</strong> {app.matchExplanationSummary}</p>
                  )}
                  {(app.matchScore != null || app.matchExplanationSummary) && (
                    <button className="btn btn-link btn-sm ps-0" onClick={() => toggleMatchDetails(app.applicationId)}>
                      {expandedMatchId === app.applicationId ? 'Hide AI match details' : 'View AI match details (why / what\'s missing)'}
                    </button>
                  )}
                  {expandedMatchId === app.applicationId && (
                    <div className="border rounded p-2 mt-1 bg-light" style={{ maxWidth: 480 }}>
                      {matchLoadingId === app.applicationId ? (
                        <div className="small text-muted">Analyzing...</div>
                      ) : matchDetails[app.applicationId] ? (
                        <>
                          <p className="small mb-1">{matchDetails[app.applicationId].explanationSummary}</p>
                          {matchDetails[app.applicationId].matchedSkills?.length > 0 && (
                            <p className="small mb-1">
                              <strong>Matched:</strong> {matchDetails[app.applicationId].matchedSkills.join(', ')}
                            </p>
                          )}
                          {matchDetails[app.applicationId].missingSkills?.length > 0 && (
                            <p className="small mb-0 text-muted">
                              <strong>Missing:</strong> {matchDetails[app.applicationId].missingSkills.join(', ')}
                            </p>
                          )}
                        </>
                      ) : (
                        <div className="small text-muted">No AI match details available yet.</div>
                      )}
                    </div>
                  )}
                </div>
                <div className="d-flex flex-column gap-2 align-items-end">
                  {app.status !== 'Withdrawn' && (
                    <>
                      <button className="btn btn-outline-primary btn-sm"
                        onClick={() => navigate(`/employer/candidate-profile/${app.applicationId}`)}>
                        View Profile
                      </button>
                      <button className="btn btn-outline-secondary btn-sm"
                        onClick={() => handleDownloadResume(app.resumeId, app.resumeFileName)}>
                        Download Resume
                      </button>
                    </>
                  )}
                  {app.status !== 'Withdrawn' && app.status !== 'Rejected' && app.status !== 'Hired' && (
                    <select className="form-select form-select-sm"
                      value={app.status}
                      onChange={e => handleStatusChange(app.applicationId, e.target.value)}>
                      <option value="Applied">Applied</option>
                      <option value="Reviewed">Reviewed</option>
                      <option value="Shortlisted">Shortlisted</option>
                      <option value="Hired">Hired</option>
                      <option value="Rejected">Rejected</option>
                    </select>
                  )}
                </div>
              </div>
            </div>
          </div>
        ))
      )}
    </div>
  )
}
