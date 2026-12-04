angular.module('courseApp')
    .factory('authService', ['$http', '$window', function ($http, $window) {
        var storage = $window.sessionStorage;

        function logout() {
            storage.removeItem('token');
            storage.removeItem('name');
            storage.removeItem('role');
        }

        return {
            register: function (details) {
                return $http.post('api/auth/register', details);
            },
            login: function (credentials) {
                return $http.post('api/auth/login', credentials).then(function (response) {
                    storage.setItem('token', response.data.token);
                    storage.setItem('name', response.data.name);
                    storage.setItem('role', response.data.role);
                    return response.data;
                });
            },
            logout: logout,
            getToken: function () { return storage.getItem('token'); },
            getName: function () { return storage.getItem('name'); },
            getRole: function () { return storage.getItem('role'); },
            isLoggedIn: function () { return !!storage.getItem('token'); },
            // Only controls what the UI shows. The API enforces the real permission.
            isAdmin: function () { return storage.getItem('role') === 'Admin'; },
            canManageCourses: function () { return ['Teacher', 'Admin'].indexOf(storage.getItem('role')) !== -1; }
        };
    }])

    .factory('authInterceptor', ['$q', '$injector', '$location', function ($q, $injector, $location) {
        // authService depends on $http, so it is looked up lazily to avoid a circular dependency.
        function auth() { return $injector.get('authService'); }

        return {
            request: function (config) {
                var token = auth().getToken();
                if (token) {
                    config.headers.Authorization = 'Bearer ' + token;
                }
                return config;
            },
            responseError: function (rejection) {
                // An expired or invalid token sends the user back to the login page.
                if (rejection.status === 401 && auth().isLoggedIn()) {
                    auth().logout();
                    $location.path('/login');
                }
                return $q.reject(rejection);
            }
        };
    }])

    .factory('courseService', ['$http', function ($http) {
        var url = 'api/courses';
        return {
            getAll: function () { return $http.get(url); },
            create: function (course) { return $http.post(url, course); },
            update: function (id, course) { return $http.put(url + '/' + id, course); },
            remove: function (id) { return $http.delete(url + '/' + id); }
        };
    }])

    .factory('userService', ['$http', function ($http) {
        var url = 'api/users';
        return {
            getAll: function () { return $http.get(url); },
            create: function (user) { return $http.post(url, user); },
            update: function (id, user) { return $http.put(url + '/' + id, user); },
            remove: function (id) { return $http.delete(url + '/' + id); }
        };
    }])

    // Turns an API error response into one readable sentence.
    .factory('errorMessage', function () {
        return function (response, fallback) {
            var data = response && response.data;
            if (data && data.message) { return data.message; }
            if (data && data.errors) {
                return Object.keys(data.errors).map(function (key) { return data.errors[key].join(' '); }).join(' ');
            }
            if (response && response.status === 403) { return 'You do not have permission to do that.'; }
            return fallback;
        };
    });
