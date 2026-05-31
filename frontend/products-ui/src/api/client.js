import axios from 'axios';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5170',
});

let authAccessors = {
  getSession: () => ({}),
  onSessionUpdate: () => {},
  onLogout: () => {},
};

export function setAuthToken(token) {
  if (token) {
    api.defaults.headers.common.Authorization = `Bearer ${token}`;
  } else {
    delete api.defaults.headers.common.Authorization;
  }
}

export function configureAuthHandlers(accessors) {
  authAccessors = { ...authAccessors, ...accessors };
}

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;
    const status = error.response?.status;
    const session = authAccessors.getSession();

    if (status !== 401 || originalRequest?._retry || !session?.refreshToken || originalRequest?.url?.includes('/api/auth/refresh')) {
      return Promise.reject(error);
    }

    originalRequest._retry = true;

    try {
      const nextSession = await refreshSession(session.refreshToken);
      authAccessors.onSessionUpdate(nextSession);
      originalRequest.headers = {
        ...originalRequest.headers,
        Authorization: `Bearer ${nextSession.token}`,
      };
      return api(originalRequest);
    } catch (refreshError) {
      authAccessors.onLogout();
      return Promise.reject(refreshError);
    }
  },
);

export async function login(credentials) {
  const { data } = await api.post('/api/auth/login', credentials);
  return data;
}

export async function refreshSession(refreshToken) {
  const { data } = await api.post('/api/auth/refresh', { refreshToken });
  return data;
}

export async function getCurrentUser() {
  const { data } = await api.get('/api/auth/me');
  return data;
}

export async function forgotPassword(email) {
  const { data } = await api.post('/api/auth/forgot-password', { email });
  return data;
}

export async function resetPassword(payload) {
  await api.post('/api/auth/reset-password', payload);
}

export async function changePassword(payload) {
  await api.post('/api/auth/change-password', payload);
}

export async function getProducts({
  colour,
  search,
  sortBy = 'name',
  sortDirection = 'asc',
  pageNumber = 1,
  pageSize = 5,
} = {}) {
  const { data } = await api.get('/api/products/search', {
    params: {
      colour: colour || undefined,
      search: search || undefined,
      sortBy,
      sortDirection,
      pageNumber,
      pageSize,
    },
  });
  return data;
}

export async function getProductStats() {
  const { data } = await api.get('/api/products/stats');
  return data;
}

export async function createProduct(product) {
  const { data } = await api.post('/api/products', product);
  return data;
}
