import { useState, useEffect, useRef } from 'react'
import api from '../../services/api'

export default function CareerAdvisor() {
  const [messages, setMessages] = useState([])
  const [input, setInput] = useState('')
  const [loading, setLoading] = useState(true)
  const [sending, setSending] = useState(false)
  const [error, setError] = useState(null)
  const bottomRef = useRef(null)

  useEffect(() => {
    api.get('/career-advisor/history')
      .then(res => setMessages(res.data))
      .catch(err => console.error(err))
      .finally(() => setLoading(false))
  }, [])

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' })
  }, [messages])

  const handleSend = async (e) => {
    e.preventDefault()
    const text = input.trim()
    if (!text || sending) return

    setSending(true)
    setError(null)
    setInput('')
    try {
      const res = await api.post('/career-advisor/messages', { message: text })
      setMessages(prev => [...prev, res.data.userMessage, res.data.assistantMessage])
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to send message.')
    } finally {
      setSending(false)
    }
  }

  if (loading) return <div className="text-center py-5"><div className="spinner-border text-primary" /></div>

  return (
    <div>
      <h4 className="mb-1">Career Advisor</h4>
      <p className="text-muted mb-4">Ask about your career growth, skills, or internal opportunities.</p>

      {error && <div className="alert alert-danger">{error}</div>}

      <div className="card shadow-sm mb-3">
        <div className="card-body" style={{ height: '55vh', overflowY: 'auto' }}>
          {messages.length === 0 ? (
            <div className="text-center text-muted py-5">
              <p>No messages yet.</p>
              <small>Try asking "What skills should I develop for a senior developer role?"</small>
            </div>
          ) : (
            messages.map(msg => (
              <div key={msg.chatMessageId}
                className={`d-flex mb-3 ${msg.sender === 'User' ? 'justify-content-end' : 'justify-content-start'}`}>
                <div className={`p-2 px-3 rounded-3 ${msg.sender === 'User' ? 'bg-primary text-white' : 'bg-light border'}`}
                  style={{ maxWidth: '75%', whiteSpace: 'pre-line' }}>
                  {msg.content}
                </div>
              </div>
            ))
          )}
          <div ref={bottomRef} />
        </div>
      </div>

      <form onSubmit={handleSend} className="d-flex gap-2">
        <input type="text" className="form-control" placeholder="Type your question..."
          value={input} onChange={e => setInput(e.target.value)} disabled={sending} />
        <button type="submit" className="btn btn-primary" disabled={sending || !input.trim()}>
          {sending ? 'Sending...' : 'Send'}
        </button>
      </form>
    </div>
  )
}
