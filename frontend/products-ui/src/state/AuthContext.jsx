import { createContext, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { configureAuthHandlers, getCurrentUser, setAuthToken } from '../api/client.js';

const AuthContext = createContext(null);
const emptySession = { token: '', refreshToken: '', username: '', email: '', role: '', expiresAt: '', refreshTokenExpiresAt: '' };

function normalizeSession(nextSession = {}) {
  return {
    ...emptySession,
    ...nextSession,
  };
}

export function AuthProvider({ children }) {
  const [session, setSession] = useState(() => {
    const stored = localStorage.getItem('products.session');
    return stored ? normalizeSession(JSON.parse(stored)) : emptySession;
  });
  const sessionRef = useRef(session);

  useEffect(() => {
    sessionRef.current = session;
    setAuthToken(session.token);
    if (session.token) {
      localStorage.setItem('products.session', JSON.stringify(session));
    } else {
      localStorage.removeItem('products.session');
    }
  }, [session]);

  useEffect(() => {
    configureAuthHandlers({
      getSession: () => sessionRef.current,
      onSessionUpdate: (nextSession) => setSession((current) => normalizeSession({ ...current, ...nextSession })),
      onLogout: () => setSession(emptySession),
    });
  }, []);

  useEffect(() => {
    if (!session.token || session.email) {
      return;
    }

    let cancelled = false;
    getCurrentUser()
      .then((user) => {
        if (!cancelled) {
          setSession((current) => normalizeSession({ ...current, ...user }));
        }
      })
      .catch(() => {
        if (!cancelled) {
          setSession(emptySession);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [session.token, session.email]);

  const value = useMemo(() => ({
    token: session.token,
    refreshToken: session.refreshToken,
    username: session.username,
    email: session.email,
    role: session.role,
    isAdmin: session.role === 'Administrator',
    login: (nextSession) => setSession(normalizeSession(nextSession)),
    updateSession: (nextSession) => setSession((current) => normalizeSession({ ...current, ...nextSession })),
    logout: () => setSession(emptySession),
  }), [session]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within AuthProvider');
  }

  return context;
}
