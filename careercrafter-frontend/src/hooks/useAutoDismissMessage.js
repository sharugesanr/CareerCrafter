import { useEffect } from 'react'

/**
 * Phase 9: every page's transient status banner ("Job posted successfully.", "Resume
 * uploaded successfully.", etc.) followed the same pattern — `const [message, setMessage] =
 * useState(null)`, rendered as `{message && <div className={`alert alert-${message.type}`}>...`
 * — but nothing ever cleared it, so it sat on screen until the next action happened to
 * overwrite or clear it. This hook is the one place that auto-clear logic lives; every page
 * using the message/setMessage pattern calls it once instead of re-implementing a timer.
 *
 * @param {{ type: string, text: string } | null} message
 * @param {(value: null) => void} setMessage
 * @param {number} delayMs how long the message stays visible before auto-clearing (default 3s)
 */
export default function useAutoDismissMessage(message, setMessage, delayMs = 3000) {
  useEffect(() => {
    if (!message) return
    const timer = setTimeout(() => setMessage(null), delayMs)
    return () => clearTimeout(timer)
  }, [message, setMessage, delayMs])
}
