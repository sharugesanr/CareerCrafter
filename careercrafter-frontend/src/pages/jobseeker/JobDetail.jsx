import { useState, useEffect } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import api from '../../services/api'
import useAutoDismissMessage from '../../hooks/useAutoDismissMessage'

const APPLICATION_STATUS_BADGE = {
  Applied: 'primary', Reviewed: 'info', Shortlisted: 'success',
  Hired: 'dark', Rejected: 'danger', Withdrawn: 'secondary'
}

/**
 * Enterprise Architecture Refactor, Phase 9 (items 6 & 7):
 *  - item 7: the apply card used to always show the resume-picker/apply form, even after the
 *    candidate had already applied for this job — nothing stopped them from trying again (the
 *    backend already rejects a duplicate with DuplicateException, but the UI never reflected
 *    that). Now it cross-references GET /applications/my-applications by jobId and swaps the
 *    apply form for an "Already Applied" status card once a match is found.
 *  - item 6: while the apply form is still showing (i.e. not yet applied), each resume in the
 *    picker is scored against this specific job via GET /jobs/{id}/resume-matches, so the
 *    candidate can see which resume fits best — and why — before choosing one.
 */
export default function JobDetail() {
  const { id } = useParams()
  const navigate = useNavigate()
  const [job, setJob] = useState(null)
  const [resumes, setResumes] = useState([])
  const [selectedResume, setSelectedResume] = useState('')
  const [coverNote, setCoverNote] = useState('')
  const [loading, setLoading] = useState(true)
  const [applying, setApplying] = useState(false)
  const [message, setMessage] = useState(null)
  useAutoDismissMessage(message, setMessage)
  const [matchExplanation, setMatchExplanation] = useState(null)
  const [matchLoading, setMatchLoading] = useState(true)

  const [existingApplication, setExistingApplication] = useState(null)
  const [resumeMatches, setResumeMatches] = useState({}) // resumeId -> ResumeMatchDto
  const [resumeMatchesLoading, setResumeMatchesLoading] = useState(true)

  useEffect(() => {
    const fetchData = async () => {
      try {
        const [jobRes, resumeRes, myApplicationsRes] = await Promise.all([
          api.get(`/jobs/${id}`),
          api.get('/resume'),
          api.get('/applications/my-applications')
        ])
        setJob(jobRes.data)
        setResumes(resumeRes.data)

        const alreadyApplied = myApplicationsRes.data.find(a => String(a.jobId) === String(id))
        setExistingApplication(alreadyApplied || null)
      } catch (err) {
        console.error(err)
      } finally {
        setLoading(false)
      }
    }
    fetchData()

    // Match explanation is fetched separately — a Groq call, so it's slower than the job
    // details above and shouldn't block showing the rest of the page.
    api.get(`/jobs/${id}/match-explanation`)
      .then(res => setMatchExplanation(res.data))
      .catch(err => console.error('Failed to load match explanation', err))
      .finally(() => setMatchLoading(false))
  }, [id])

  // Item 6: only worth scoring resumes against this job while the candidate can still pick one
  // to apply with — skip it entirely once they've already applied.
  useEffect(() => {
    if (loading || existingApplication) {
      setResumeMatchesLoading(false)
      return
    }

    setResumeMatchesLoading(true)
    api.get(`/jobs/${id}/resume-matches`)
      .then(res => {
        const byResumeId = {}
        res.data.forEach(m => { byResumeId[m.resumeId] = m })
        setResumeMatches(byResumeId)
      })
      .catch(err => console.error('Failed to load per-resume match scores', err))
      .finally(() => setResumeMatchesLoading(false))
  }, [id, loading, existingApplication])

  const handleApply = async () => {
    if (!selectedResume) { setMessage({ type: 'danger', text: 'Please select a resume.' }); return }
    setApplying(true)
    try {
      const res = await api.post('/applications', {
        jobId: parseInt(id),
        resumeId: parseInt(selectedResume),
        coverNote
      })
      setMessage({ type: 'success', text: 'Application submitted successfully!' })
      setExistingApplication(res.data)
    } catch (err) {
      setMessage({ type: 'danger', text: err.response?.data?.message || 'Failed to apply.' })
    } finally {
      setApplying(false)
    }
  }

  if (loading) return <div className="text-center py-5"><div className="spinner-border text-primary" /></div>
  if (!job) return <div className="text-center text-muted py-5">Job not found.</div>

  const appliedResumeFileName = existingApplication
    ? resumes.find(r => r.resumeId === existingApplication.resumeId)?.fileName
    : null

  return (
    <div className="row">
      <div className="col-md-8">
        <button className="btn btn-link ps-0 mb-3" onClick={() => navigate(-1)}>← Back</button>
        <h4>{job.title}</h4>
        <p className="text-muted">{job.companyName} · {job.location}</p>
        <div className="mb-2">
          <span className="badge bg-secondary me-2">{job.jobType}</span>
          <span className="badge bg-light text-dark border">{job.salaryRange}</span>
        </div>
        <hr />
        <h6>Description</h6>
        <p style={{ whiteSpace: 'pre-line' }}>{job.description}</p>
        <h6>Required Skills</h6>
        <p>{job.requiredSkills || 'Not specified'}</p>
        {job.deadline && <p className="text-muted small">Deadline: {new Date(job.deadline).toLocaleDateString()}</p>}

        {matchLoading ? (
          <div className="text-muted small">Computing your match score...</div>
        ) : matchExplanation && (
          <div className="card p-3 mt-3 shadow-sm">
            <div className="d-flex align-items-center mb-2">
              <h6 className="mb-0 me-2">Why this match</h6>
              <span className="badge bg-success">{Math.round(matchExplanation.overallScore)}% match</span>
            </div>
            <p className="mb-2">{matchExplanation.explanationSummary}</p>
            {matchExplanation.matchedSkills.length > 0 && (
              <p className="small mb-1">
                <strong>Matched:</strong> {matchExplanation.matchedSkills.join(', ')}
              </p>
            )}
            {matchExplanation.missingSkills.length > 0 && (
              <>
                <p className="small mb-2 text-muted">
                  <strong>Missing:</strong> {matchExplanation.missingSkills.join(', ')}
                </p>
                <button className="btn btn-outline-success btn-sm"
                  onClick={() => navigate(`/jobseeker/jobs/${id}/learning`)}>
                  View Learning Recommendations
                </button>
              </>
            )}
          </div>
        )}
      </div>

      <div className="col-md-4">
        {message && <div className={`alert alert-${message.type}`}>{message.text}</div>}
        {existingApplication ? (
          <div className="card p-3 shadow-sm">
            <h6 className="mb-3">Already Applied</h6>
            <p className="mb-2">
              <span className={`badge bg-${APPLICATION_STATUS_BADGE[existingApplication.status] || 'secondary'}`}>
                {existingApplication.status}
              </span>
            </p>
            <p className="small mb-1"><strong>Resume submitted:</strong> {appliedResumeFileName || `Resume #${existingApplication.resumeId}`}</p>
            {existingApplication.appliedAt && (
              <p className="small text-muted mb-1">
                Applied on {new Date(existingApplication.appliedAt).toLocaleDateString()}
              </p>
            )}
            {existingApplication.matchScore != null && (
              <p className="small mb-0"><strong>AI match score:</strong> {Math.round(existingApplication.matchScore)}%</p>
            )}
          </div>
        ) : (
          <div className="card p-3 shadow-sm">
            <h6 className="mb-3">Apply for this job</h6>
            <div className="mb-3">
              <label className="form-label">Select Resume</label>
              {resumes.length === 0 ? (
                <small className="text-danger">No resumes uploaded. <a href="/jobseeker/resumes">Upload one</a></small>
              ) : (
                <div className="d-flex flex-column gap-2">
                  {resumes.map(r => {
                    const match = resumeMatches[r.resumeId]
                    const isSelected = selectedResume === String(r.resumeId)
                    return (
                      <label key={r.resumeId}
                        className={`border rounded p-2 mb-0 ${isSelected ? 'border-primary bg-light' : ''}`}
                        style={{ cursor: 'pointer' }}>
                        <div className="d-flex justify-content-between align-items-start">
                          <div className="form-check mb-0">
                            <input className="form-check-input" type="radio" name="resumeChoice"
                              checked={isSelected}
                              onChange={() => setSelectedResume(String(r.resumeId))} />
                            <span className="form-check-label ms-1">{r.fileName}</span>
                          </div>
                          {resumeMatchesLoading ? (
                            <span className="text-muted small">Scoring...</span>
                          ) : match?.analyzed ? (
                            <span className="badge bg-success">{Math.round(match.overallScore)}%</span>
                          ) : match ? (
                            <span className="badge bg-secondary">N/A</span>
                          ) : null}
                        </div>
                        {match && (
                          <p className="small text-muted mb-0 mt-1">{match.explanationSummary}</p>
                        )}
                      </label>
                    )
                  })}
                </div>
              )}
            </div>
            <div className="mb-3">
              <label className="form-label">Cover Note (optional)</label>
              <textarea className="form-control" rows={3} value={coverNote}
                onChange={e => setCoverNote(e.target.value)} placeholder="Write a short note..." />
            </div>
            <button className="btn btn-primary w-100" onClick={handleApply} disabled={applying}>
              {applying ? 'Applying...' : 'Apply Now'}
            </button>
          </div>
        )}
      </div>
    </div>
  )
}
